using System.Data.Common;
using Ems.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ems.Demo.Data;

/// <summary>
/// The text columns use SQL Server's case-insensitive collation, which SQLite has never heard of. Registering one under
/// that name on every connection makes "Hilton" and "HILTON" the same name here too, unique indexes included. The
/// application tests do the same.
/// </summary>
public sealed class TextCollation : DbConnectionInterceptor
{
    public static readonly TextCollation Instance = new();

    public static void Register(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        connection.CreateCollation(EmsDbContext.TextCollation, StringComparer.OrdinalIgnoreCase.Compare);
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) => Register((SqliteConnection)connection);

    public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Register((SqliteConnection)connection);
        return Task.CompletedTask;
    }
}
