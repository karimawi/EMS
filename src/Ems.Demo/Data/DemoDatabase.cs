using Ems.Application.Invites;
using Ems.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;

namespace Ems.Demo.Data;

/// <summary>
/// The demo's database: SQLite in the page's memory, with a copy kept in this browser (IndexedDB) so changes are still
/// there after a reload, in a new tab or on the next visit. A first visit, or a copy made before the schema last
/// changed, starts from the sample event instead.
/// </summary>
public sealed partial class DemoDatabase(
    IDbContextFactory<EmsDbContext> dbFactory,
    EventCalendar calendar,
    TimeProvider clock,
    DemoWrites writes,
    IJSRuntime js,
    ILogger<DemoDatabase> logger) : IAsyncDisposable
{
    /// <summary>A named in-memory database with a shared cache, which lives as long as one connection to it is open.</summary>
    public const string ConnectionString = "Data Source=ems-demo;Mode=Memory;Cache=Shared";

    // SQLite copies a database from one connection to another, so the copy goes in and out through a file in the
    // browser's in-memory file system.
    private const string CopyFile = "/tmp/ems-demo.db";

    // Saves come in bursts (an import, a form saving a few things), so wait for the burst to end.
    private static readonly TimeSpan SaveAfter = TimeSpan.FromMilliseconds(250);

    private SqliteConnection? _keepAlive;
    private IJSObjectReference? _store;
    private CancellationTokenSource? _pendingSave;
    private string _version = string.Empty;
    private bool _resetting;

    /// <summary>Opens the database, from this browser's copy when there's one, and starts keeping that copy up to date.</summary>
    public async Task OpenAsync()
    {
        _keepAlive = new SqliteConnection(ConnectionString);
        await _keepAlive.OpenAsync();
        TextCollation.Register(_keepAlive);
        _store = await js.InvokeAsync<IJSObjectReference>("import", "./js/demo-store.js");

        // A copy only fits the schema it was made with, so copies are labelled with the latest migration, which
        // changes whenever the schema does.
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            _version = db.Database.GetMigrations().LastOrDefault() ?? "none";
        }

        if (!await RestoreAsync())
        {
            await using (var db = await dbFactory.CreateDbContextAsync())
            {
                await db.CreateSampleDatabaseAsync(calendar.FirstDay, clock.GetUtcNow().UtcDateTime);
            }

            await SaveAsync();
        }

        writes.Written += ScheduleSave;
    }

    /// <summary>Forgets this browser's copy. The page reloads straight after, and starts from the sample event again.</summary>
    public async Task ResetAsync()
    {
        _resetting = true;
        _pendingSave?.Cancel();
        if (_store is not null)
        {
            await _store.InvokeVoidAsync("clear");
        }
    }

    public async ValueTask DisposeAsync()
    {
        writes.Written -= ScheduleSave;
        _pendingSave?.Cancel();
        _pendingSave?.Dispose();
        if (_store is not null)
        {
            await _store.DisposeAsync();
        }

        if (_keepAlive is not null)
        {
            await _keepAlive.DisposeAsync();
        }
    }

    private async Task<bool> RestoreAsync()
    {
        byte[]? copy;
        try
        {
            copy = await _store!.InvokeAsync<byte[]?>("load", _version);
        }
        catch (JSException exception)
        {
            LogStoreUnavailable(logger, exception);
            return false;
        }

        if (copy is not { Length: > 0 })
        {
            return false;
        }

        try
        {
            await File.WriteAllBytesAsync(CopyFile, copy);
            using (var file = new SqliteConnection($"Data Source={CopyFile};Mode=ReadOnly;Pooling=False"))
            {
                file.Open();
                file.BackupDatabase(_keepAlive!);
            }

            return true;
        }
        catch (SqliteException exception)
        {
            // Not a database we can read. Empty this one again and start over from the sample event.
            LogCopyUnreadable(logger, exception);
            using var empty = new SqliteConnection("Data Source=:memory:");
            empty.Open();
            empty.BackupDatabase(_keepAlive!);
            return false;
        }
        finally
        {
            File.Delete(CopyFile);
        }
    }

    private void ScheduleSave()
    {
        if (_resetting)
        {
            return;
        }

        _pendingSave?.Cancel();
        _pendingSave?.Dispose();
        _pendingSave = new CancellationTokenSource();
        _ = SaveLaterAsync(_pendingSave.Token);
    }

    private async Task SaveLaterAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(SaveAfter, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        if (_resetting)
        {
            return;
        }

        try
        {
            using (var file = new SqliteConnection($"Data Source={CopyFile};Pooling=False"))
            {
                file.Open();
                _keepAlive!.BackupDatabase(file);
            }

            var copy = await File.ReadAllBytesAsync(CopyFile);
            await _store!.InvokeVoidAsync("save", _version, copy);
        }
        catch (Exception exception) when (exception is JSException or SqliteException or IOException)
        {
            // The page keeps working; this change just won't be there after a reload.
            LogSaveFailed(logger, exception);
        }
        finally
        {
            File.Delete(CopyFile);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "This browser won't let the demo keep its data, so changes last until the page is closed.")]
    private static partial void LogStoreUnavailable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The demo data saved in this browser couldn't be read, so the demo starts over.")]
    private static partial void LogCopyUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The demo couldn't save its data in this browser.")]
    private static partial void LogSaveFailed(ILogger logger, Exception exception);
}
