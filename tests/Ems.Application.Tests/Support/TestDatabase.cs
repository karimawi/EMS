using System.Data.Common;
using Ems.Application.Abstractions;
using Ems.Infrastructure.Import;
using Ems.Infrastructure.Messaging;
using Ems.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Ems.Application.Tests.Support;

/// <summary>
/// A fresh, isolated database per test, wired into the real application services.
/// </summary>
/// <remarks>
/// SQLite in memory by default, so the suite runs anywhere in seconds. Set <c>EMS_TEST_SQLSERVER</c> to a SQL Server
/// connection string (without a database name) to run the same tests through the real migrations on SQL Server.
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
            .BuildServiceProvider(validateScopes: true);
        _scope = _services.CreateAsyncScope();
    }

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

        // A named, shared-cache in-memory database lives as long as one connection stays open, and lets every
        // context open its own connection, so concurrent reads behave like they do against a real server.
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
    }

    private sealed class Factory(DbContextOptions<EmsDbContext> options) : IEmsDbContextFactory
    {
        public Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IEmsDbContext>(new EmsDbContext(options));
    }

    /// <summary>
    /// Gives every SQLite connection the SQL Server collation the model names for text columns, with the same meaning
    /// (case-insensitive), so unique names behave as they do on SQL Server.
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
