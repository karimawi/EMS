using Ems.Application.Invites;
using Ems.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ems.Infrastructure.Persistence;

public static partial class DatabaseInitializer
{
    /// <summary>Migrates the schema and seeds the demo data, depending on what <see cref="DatabaseOptions"/> says.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer).FullName!);
        var contextFactory = services.GetRequiredService<IDbContextFactory<EmsDbContext>>();

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (options.MigrateOnStartup)
        {
            await db.Database.MigrateAsync(cancellationToken);
            LogMigrated(logger);
        }

        // Someone emptied it for the real event with ems-demo clear: leave it empty.
        if (options.SeedSampleData && !await DemoData.WasEmptiedAsync(db, cancellationToken))
        {
            var nowUtc = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
            var firstDay = services.GetRequiredService<EventCalendar>().FirstDay;
            if (await SampleData.SeedAsync(db, firstDay, nowUtc, cancellationToken))
            {
                LogSeeded(logger);
            }
        }
    }

    /// <summary>
    /// For a database that only lives in memory, like the browser demo's: creates the schema straight from the model
    /// (the migrations are SQL Server's) and fills it with the sample event, starting on <paramref name="firstDay"/>.
    /// </summary>
    public static async Task CreateSampleDatabaseAsync(this EmsDbContext db, DateOnly firstDay, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await SampleData.SeedAsync(db, firstDay, nowUtc, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database schema is up to date.")]
    private static partial void LogMigrated(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded the empty database with the sample event.")]
    private static partial void LogSeeded(ILogger logger);
}
