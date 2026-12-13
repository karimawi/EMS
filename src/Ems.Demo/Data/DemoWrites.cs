using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ems.Demo.Data;

/// <summary>
/// Tells <see cref="DemoDatabase"/> that something was written, so it can keep a copy in the browser. Saves come through
/// SaveChanges; a bulk delete like ExecuteDelete only shows up as a command, so both are watched.
/// </summary>
public sealed class DemoWrites : ISaveChangesInterceptor, IDbCommandInterceptor
{
    public event Action? Written;

    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Written?.Invoke();
        return result;
    }

    public ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Written?.Invoke();
        return ValueTask.FromResult(result);
    }

    public int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    {
        Written?.Invoke();
        return result;
    }

    public ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Written?.Invoke();
        return ValueTask.FromResult(result);
    }
}
