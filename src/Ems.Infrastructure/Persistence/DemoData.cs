using System.Globalization;
using Ems.Domain.Sectors;
using Ems.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence;

/// <summary>What the demo commands found or did, in sentences for the person at the terminal.</summary>
public sealed record DemoReport(bool Succeeded, IReadOnlyList<string> Lines);

/// <summary>
/// Puts the event's data aside, brings the demo back, and decides what the demo is. Everything stays inside the
/// database, in schemas of its own, so it lives in the same volume and the same backups as the event itself:
/// <list type="bullet">
/// <item><c>demo</c> holds the saved demo, a copy of every table taken by <see cref="SaveAsync"/>.</item>
/// <item><c>archive_yyyyMMdd_HHmmss</c> holds whatever <see cref="ClearAsync"/> took out, so nothing is ever lost.</item>
/// </list>
/// SQL Server only: the copies are plain <c>SELECT … INTO</c> statements and identity inserts, run in one transaction.
/// </summary>
public static class DemoData
{
    private const string DemoSchema = "demo";
    private const string SavedMarker = "__Saved";
    private const string EmptiedMarker = "__Emptied";

    /// <summary>The event's tables, parents before children. Everything in dbo but the migrations history.</summary>
    private static async Task<IReadOnlyList<string>> TablesAsync(EmsDbContext db, CancellationToken cancellationToken)
    {
        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo') AND name <> N'__EFMigrationsHistory'")
            .ToListAsync(cancellationToken);
        var links = await db.Database
            .SqlQueryRaw<TableLink>(
                "SELECT OBJECT_NAME(parent_object_id) AS Child, OBJECT_NAME(referenced_object_id) AS Parent FROM sys.foreign_keys " +
                "WHERE OBJECT_SCHEMA_NAME(parent_object_id) = N'dbo' AND parent_object_id <> referenced_object_id")
            .ToListAsync(cancellationToken);

        // A table goes once every table it points at has gone before it.
        var ordered = new List<string>();
        var left = tables.Order(StringComparer.Ordinal).ToList();
        while (left.Count > 0)
        {
            var ready = left.Where(table => !links.Any(link => link.Child == table && left.Contains(link.Parent) && link.Parent != table)).ToList();
            if (ready.Count == 0)
            {
                throw new InvalidOperationException($"The tables {string.Join(", ", left)} point at each other in a circle.");
            }

            ordered.AddRange(ready);
            left.RemoveAll(ready.Contains);
        }

        return ordered;
    }

    /// <summary>Whether someone emptied the database on purpose, so starting the app shouldn't fill it with the sample event.</summary>
    public static async Task<bool> WasEmptiedAsync(EmsDbContext db, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Database.IsSqlServer() && await ExistsAsync(db, DemoSchema, EmptiedMarker, cancellationToken);
    }

    /// <summary>Saves everything in the database now as the demo, replacing the demo saved before.</summary>
    public static async Task<DemoReport> SaveAsync(EmsDbContext db, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (RequireSqlServer(db) is { } refusal)
        {
            return refusal;
        }

        var tables = await TablesAsync(db, cancellationToken);
        var emptied = await WasEmptiedAsync(db, cancellationToken);
        var counts = await InTransactionAsync(db, async () =>
        {
            await DropSchemaAsync(db, DemoSchema, cancellationToken);
            var counts = await CopyOutAsync(db, tables, DemoSchema, cancellationToken);
            await MarkAsync(db, SavedMarker, nowUtc, cancellationToken);
            if (emptied)
            {
                await MarkAsync(db, EmptiedMarker, nowUtc, cancellationToken);
            }

            return counts;
        }, cancellationToken);

        return new DemoReport(true, ["Saved what's in the database now as the demo data:", .. Describe(counts)]);
    }

    /// <summary>
    /// Moves everything into a new archive schema and leaves the database empty for the real event, with the starter
    /// sectors. Starting the app won't fill it with the sample event any more; <see cref="LoadAsync"/> brings the demo back.
    /// </summary>
    public static async Task<DemoReport> ClearAsync(EmsDbContext db, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (RequireSqlServer(db) is { } refusal)
        {
            return refusal;
        }

        var tables = await TablesAsync(db, cancellationToken);
        var archive = "archive_" + nowUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var counts = await InTransactionAsync(db, async () =>
        {
            var counts = await CopyOutAsync(db, tables, archive, cancellationToken);
            await DeleteAllAsync(db, tables, cancellationToken);
            db.Sectors.AddRange(SectorCatalog.Defaults.Select(sector => new Sector(sector.Name, sector.Icon)));
            await db.SaveChangesAsync(cancellationToken);
            await MarkAsync(db, EmptiedMarker, nowUtc, cancellationToken);
            return counts;
        }, cancellationToken);

        return new DemoReport(true,
        [
            $"Moved everything into the {archive} schema and emptied the database, keeping the {SectorCatalog.Defaults.Count} starter sectors.",
            .. Describe(counts),
            "Starting the app won't fill it with the sample event. Bring the demo back with: ems-demo load",
        ]);
    }

    /// <summary>
    /// Fills an empty database with the demo: the one saved with <see cref="SaveAsync"/>, or the built-in sample event
    /// when none was saved. Refuses when the database holds anything but sectors, so the real event is never mixed in.
    /// </summary>
    public static async Task<DemoReport> LoadAsync(EmsDbContext db, DateOnly firstDay, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (RequireSqlServer(db) is { } refusal)
        {
            return refusal;
        }

        var tables = await TablesAsync(db, cancellationToken);
        var occupied = new List<string>();
        foreach (var table in tables.Where(table => table != "Sectors"))
        {
            if (await CountAsync(db, "dbo", table, cancellationToken) > 0)
            {
                occupied.Add(table);
            }
        }

        if (occupied.Count > 0)
        {
            return new DemoReport(false,
            [
                $"The database isn't empty ({string.Join(", ", occupied)}), so the demo would mix with what's there.",
                "Move that aside first with: ems-demo clear",
            ]);
        }

        return await InTransactionAsync(db, async () =>
        {
            DemoReport report;
            if (await ExistsAsync(db, DemoSchema, SavedMarker, cancellationToken))
            {
                await DeleteAllAsync(db, tables, cancellationToken);
                var counts = await CopyInAsync(db, tables, cancellationToken);
                report = new DemoReport(true, ["Loaded the saved demo data:", .. Describe(counts)]);
            }
            else
            {
                await SampleData.SeedAsync(db, firstDay, nowUtc, cancellationToken);
                report = new DemoReport(true, ["No demo was saved, so loaded the built-in sample event."]);
            }

            await Execute(db, $"DROP TABLE IF EXISTS {Q(DemoSchema)}.{Q(EmptiedMarker)}", cancellationToken);
            return report;
        }, cancellationToken);
    }

    /// <summary>What's in the database, whether a demo is saved, and the archives cleared events went into.</summary>
    public static async Task<DemoReport> StatusAsync(EmsDbContext db, CancellationToken cancellationToken = default)
    {
        if (RequireSqlServer(db) is { } refusal)
        {
            return refusal;
        }

        var tables = await TablesAsync(db, cancellationToken);
        var now = new List<(string, int)>();
        foreach (var table in tables)
        {
            now.Add((table, await CountAsync(db, "dbo", table, cancellationToken)));
        }

        var lines = new List<string> { "In the database now:" };
        lines.AddRange(Describe(now));
        if (await WasEmptiedAsync(db, cancellationToken))
        {
            lines.Add("It was emptied with ems-demo clear, so starting the app leaves it empty.");
        }

        List<DateTime> saved = await ExistsAsync(db, DemoSchema, SavedMarker, cancellationToken)
            ? await QueryDates(db, $"SELECT TOP (1) [At] AS Value FROM {Q(DemoSchema)}.{Q(SavedMarker)}").ToListAsync(cancellationToken)
            : [];
        lines.Add(saved is [var at]
            ? $"A demo is saved (taken {at:yyyy-MM-dd HH:mm} UTC); ems-demo load uses it."
            : "No demo is saved; ems-demo load uses the built-in sample event.");

        var archives = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sys.schemas WHERE name LIKE N'archive[_]%' ORDER BY name")
            .ToListAsync(cancellationToken);
        lines.Add(archives.Count == 0 ? "No archives yet." : $"Archives of cleared data: {string.Join(", ", archives)}");
        return new DemoReport(true, lines);
    }

    // All or nothing, under the retrying execution strategy the app's connection uses: a retry starts the whole
    // transaction again, from a clean change tracker.
    private static Task<T> InTransactionAsync<T>(EmsDbContext db, Func<Task<T>> work, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await work();
            await transaction.CommitAsync(cancellationToken);
            return result;
        });

    private static DemoReport? RequireSqlServer(EmsDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Database.IsSqlServer() ? null : new DemoReport(false, ["The demo commands need SQL Server, as the Docker install uses."]);
    }

    // SELECT INTO makes each copy, identity columns and all, in a schema of its own.
    private static async Task<List<(string Table, int Rows)>> CopyOutAsync(EmsDbContext db, IReadOnlyList<string> tables, string schema, CancellationToken cancellationToken)
    {
        await Execute(db, $"IF SCHEMA_ID(N'{schema.Replace("'", "''", StringComparison.Ordinal)}') IS NULL EXEC (N'CREATE SCHEMA {Q(schema)}')", cancellationToken);
        var counts = new List<(string, int)>();
        foreach (var table in tables)
        {
            await Execute(db, $"SELECT * INTO {Q(schema)}.{Q(table)} FROM [dbo].{Q(table)}", cancellationToken);
            counts.Add((table, await CountAsync(db, schema, table, cancellationToken)));
        }

        return counts;
    }

    // Back from the saved demo, keeping every id so the links between tables hold. Columns the code has added since the
    // demo was saved take their defaults; columns it has dropped are left behind.
    private static async Task<List<(string Table, int Rows)>> CopyInAsync(EmsDbContext db, IReadOnlyList<string> tables, CancellationToken cancellationToken)
    {
        var counts = new List<(string, int)>();
        foreach (var table in tables)
        {
            if (!await ExistsAsync(db, DemoSchema, table, cancellationToken))
            {
                continue;
            }

            var columns = await db.Database
                .SqlQueryRaw<string>(
                    "SELECT target.name AS Value FROM sys.columns target " +
                    "JOIN sys.columns source ON source.object_id = OBJECT_ID({1}) AND source.name = target.name " +
                    "WHERE target.object_id = OBJECT_ID({0}) AND target.is_computed = 0 AND TYPE_NAME(target.system_type_id) <> N'timestamp'",
                    $"[dbo].{Q(table)}", $"{Q(DemoSchema)}.{Q(table)}")
                .ToListAsync(cancellationToken);
            var list = string.Join(", ", columns.Select(column => $"{Q(column)}"));
            var identity = await db.Database
                .SqlQueryRaw<int>("SELECT CAST(OBJECTPROPERTY(OBJECT_ID({0}), 'TableHasIdentity') AS int) AS Value", $"[dbo].{Q(table)}")
                .SingleAsync(cancellationToken) == 1;
            var insert = $"INSERT INTO [dbo].{Q(table)} ({list}) SELECT {list} FROM {Q(DemoSchema)}.{Q(table)};";
            await Execute(db,
                identity ? $"SET IDENTITY_INSERT [dbo].{Q(table)} ON; {insert} SET IDENTITY_INSERT [dbo].{Q(table)} OFF;" : insert,
                cancellationToken);
            counts.Add((table, await CountAsync(db, "dbo", table, cancellationToken)));
        }

        return counts;
    }

    // Children first, so no foreign key is ever left pointing at nothing.
    private static async Task DeleteAllAsync(EmsDbContext db, IReadOnlyList<string> tables, CancellationToken cancellationToken)
    {
        foreach (var table in tables.Reverse())
        {
            await Execute(db, $"DELETE FROM [dbo].{Q(table)}", cancellationToken);
        }
    }

    private static async Task DropSchemaAsync(EmsDbContext db, string schema, CancellationToken cancellationToken)
    {
        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sys.tables WHERE schema_id = SCHEMA_ID({0})", schema)
            .ToListAsync(cancellationToken);
        foreach (var table in tables)
        {
            await Execute(db, $"DROP TABLE {Q(schema)}.{Q(table)}", cancellationToken);
        }
    }

    private static async Task MarkAsync(EmsDbContext db, string marker, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await Execute(db, $"IF SCHEMA_ID(N'{DemoSchema}') IS NULL EXEC (N'CREATE SCHEMA {Q(DemoSchema)}')", cancellationToken);
        await Execute(db, $"DROP TABLE IF EXISTS {Q(DemoSchema)}.{Q(marker)}; CREATE TABLE {Q(DemoSchema)}.{Q(marker)} ([At] datetime2 NOT NULL);", cancellationToken);
        await Execute(db, $"INSERT INTO {Q(DemoSchema)}.{Q(marker)} ([At]) VALUES ({{0}})", [nowUtc], cancellationToken);
    }

    private static async Task<bool> ExistsAsync(EmsDbContext db, string schema, string table, CancellationToken cancellationToken) =>
        await db.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID({0}, N'U') IS NULL THEN 0 ELSE 1 END AS Value", $"{Q(schema)}.{Q(table)}")
            .SingleAsync(cancellationToken) == 1;

    private static Task<int> CountAsync(EmsDbContext db, string schema, string table, CancellationToken cancellationToken) =>
        QueryInt(db, $"SELECT COUNT(*) AS Value FROM {Q(schema)}.{Q(table)}").SingleAsync(cancellationToken);

    private static IEnumerable<string> Describe(IEnumerable<(string Table, int Rows)> counts) =>
        counts.Select(count => $"  {count.Table,-28} {count.Rows,6:N0} rows");

    // Names can't be SQL parameters, so the few built into a statement are quoted the way QUOTENAME does. They're all
    // ours anyway: table names read from sys.tables, and schema names made here.
    private static string Q(string name) => "[" + name.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private static Task<int> Execute(EmsDbContext db, string sql, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync(sql, cancellationToken);

    private static Task<int> Execute(EmsDbContext db, string sql, object[] parameters, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync(sql, parameters, cancellationToken);

    private static IQueryable<int> QueryInt(EmsDbContext db, string sql) => db.Database.SqlQueryRaw<int>(sql);

    private static IQueryable<DateTime> QueryDates(EmsDbContext db, string sql) => db.Database.SqlQueryRaw<DateTime>(sql);

    private sealed record TableLink(string Child, string Parent);
}
