using System.Data.Common;
using Ems.Application.Abstractions;
using Ems.Application.Invites;
using Ems.Infrastructure.Icons;
using Ems.Infrastructure.Import;
using Ems.Infrastructure.Messaging;
using Ems.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ems.Application.Tests.Support;

/// <summary>
/// A fresh database for each test, wired into the real application services.
/// </summary>
/// <remarks>
/// By default it's SQLite in memory, so the tests run anywhere in a few seconds. Set <c>EMS_TEST_SQLSERVER</c> to a SQL
/// Server connection string (leave the database name out) to run the same tests through the real migrations instead.
/// </remarks>
public sealed class TestDatabase : IAsyncDisposable
{
    private const string SqlServerVariable = "EMS_TEST_SQLSERVER";

    private readonly DbContextOptions<EmsDbContext> _options;
    private readonly SqliteConnection? _keepAlive;
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;

    private TestDatabase(DbContextOptions<EmsDbContext> options, SqliteConnection? keepAlive)
    {
        _options = options;
        _keepAlive = keepAlive;

        _services = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddSingleton<IEmsDbContextFactory>(new Factory(options))
            .AddSingleton<IChangeNotifier, InProcessChangeNotifier>()
            .AddSingleton<IHotelCsvReader, CsvHotelReader>()
            .AddSingleton<IParticipantCsvReader, CsvParticipantReader>()
            .AddSingleton<IWebsiteIconFinder>(Icons)
            .AddSingleton<IIconImageProcessor, IconImageProcessor>()
            .AddSingleton<ISsisInbox>(new SsisInbox(
                Options.Create(new SsisOptions { WatchFolder = InboxFolder, ParticipantWatchFolder = ParticipantInboxFolder }), TimeProvider.System))
            .AddSingleton(Options.Create(new EventOptions { Date = EventDay, TimeZone = "Africa/Cairo" }))
            .BuildServiceProvider(validateScopes: true);
        _scope = _services.CreateAsyncScope();
    }

    /// <summary>The day the test event takes place, a Sunday in Cairo's winter time (UTC+2).</summary>
    public static readonly DateOnly EventDay = new(2026, 11, 8);

    /// <summary>What each website "has" as its icon in this test.</summary>
    internal FakeIconFinder Icons { get; } = new();

    /// <summary>This test's own SSIS watch folder. Nothing creates it until a file is dropped.</summary>
    public string InboxFolder { get; } = Path.Combine(Path.GetTempPath(), "ems-tests", Guid.NewGuid().ToString("N"));

    /// <summary>This test's own watch folder for the participant import.</summary>
    public string ParticipantInboxFolder => InboxFolder + "-participants";

    public static bool IsSqlServer => Environment.GetEnvironmentVariable(SqlServerVariable) is { Length: > 0 };

    public static async Task<TestDatabase> CreateAsync()
    {
        if (Environment.GetEnvironmentVariable(SqlServerVariable) is { Length: > 0 } server)
        {
            var connectionString = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(server)
            {
                InitialCatalog = $"EmsTests_{Guid.NewGuid():N}",
            }.ConnectionString;
            var options = new DbContextOptionsBuilder<EmsDbContext>()
                .UseSqlServer(connectionString, sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
                .Options;

            await using var db = new EmsDbContext(options);
            await db.Database.MigrateAsync();
            return new TestDatabase(options, keepAlive: null);
        }

        // A named in-memory database with a shared cache stays alive as long as one connection is open. Every context
        // can still open its own connection, so concurrent reads behave the way they would against a real server.
        var sqlite = $"Data Source=EmsTests_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        var keepAlive = new SqliteConnection(sqlite);
        await keepAlive.OpenAsync();
        var sqliteOptions = new DbContextOptionsBuilder<EmsDbContext>()
            .UseSqlite(sqlite, options => options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .AddInterceptors(TextCollation.Instance)
            .Options;

        await using (var db = new EmsDbContext(sqliteOptions))
        {
            await db.Database.EnsureCreatedAsync();
        }

        return new TestDatabase(sqliteOptions, keepAlive);
    }

    public T Get<T>()
        where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    public EmsDbContext CreateContext() => new(_options);

    public async ValueTask DisposeAsync()
    {
        if (_keepAlive is null)
        {
            await using var db = CreateContext();
            await db.Database.EnsureDeletedAsync();
        }
        else
        {
            await _keepAlive.DisposeAsync();
        }

        await _scope.DisposeAsync();
        await _services.DisposeAsync();
        foreach (var folder in new[] { InboxFolder, ParticipantInboxFolder }.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class Factory(DbContextOptions<EmsDbContext> options) : IEmsDbContextFactory
    {
        public Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IEmsDbContext>(new EmsDbContext(options));
    }

    /// <summary>
    /// SQLite has never heard of the SQL Server collation our text columns use, so we register one with that name
    /// on every connection. It ignores case, like the real one, so unique names behave the same as on SQL Server.
    /// </summary>
    private sealed class TextCollation : DbConnectionInterceptor
    {
        public static readonly TextCollation Instance = new();

        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) => Register(connection);

        public override Task ConnectionOpenedAsync(
            DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            Register(connection);
            return Task.CompletedTask;
        }

        private static void Register(DbConnection connection) =>
            ((SqliteConnection)connection).CreateCollation(EmsDbContext.TextCollation, StringComparer.OrdinalIgnoreCase.Compare);
    }
}
