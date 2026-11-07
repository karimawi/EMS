using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Hotels;

/// <summary>One row of a file, as SSIS logged it: who or what it was about, what happened, and for participants, the detail.</summary>
public sealed record IngestedRow(string? Name, EtlImportStatus Status, EtlRecordType RecordType = EtlRecordType.Hotel, string? Detail = null);

/// <summary>One file in one SSIS run, with what happened to each of its rows.</summary>
public sealed record IngestedFile(string FileName, DateTime ProcessedAtUtc, IReadOnlyList<IngestedRow> Rows)
{
    public int Count(EtlImportStatus status) => Rows.Count(row => row.Status == status);
}

/// <summary>The SSIS side of one kind of import: what's waiting in the watch folder, and what the package has loaded.</summary>
public sealed record IngestionHistory(string? InboxLocation, IReadOnlyList<InboxFile> Waiting, IReadOnlyList<IngestedFile> Files)
{
    public bool HasInbox => InboxLocation is not null;
}

/// <summary>
/// Hands CSV files to the SSIS imports and shows what they did with them. The packages do the loading; this side
/// checks a file before it goes in the watch folder, and reads <c>dbo.ETL_ImportLogs</c> back.
/// </summary>
public interface IIngestionService
{
    /// <summary>Import files are a few hundred lines at most. Anything bigger than this isn't one.</summary>
    const int MaxFileSize = 1024 * 1024;

    /// <summary>The files waiting for SSIS, and the most recent files it processed, newest first.</summary>
    Task<IngestionHistory> GetHistoryAsync(IngestionKind kind, int fileCount = 8, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the file reads as the CSV the package expects, then puts it in that package's watch folder. The result
    /// is the name it was saved under, which differs from the original when a file of that name is still waiting.
    /// </summary>
    Task<Result<string>> DropAsync(IngestionKind kind, ImportFile file, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes a file out of the watch folder before SSIS loads it. Only files still waiting can go: once the package has
    /// loaded one and moved it into Archive, its rows are in the database and the log.
    /// </summary>
    Result RemoveWaiting(IngestionKind kind, string fileName);
}

internal sealed partial class IngestionService(
    IEmsDbContextFactory dbFactory,
    ISsisInbox inbox,
    IHotelCsvReader hotelReader,
    IParticipantCsvReader participantReader,
    IChangeNotifier notifier,
    ILogger<IngestionService> logger) : IIngestionService
{
    private static readonly EtlRecordType[] ParticipantTypes = [EtlRecordType.Investor, EtlRecordType.Presenter, EtlRecordType.Participant];

    public async Task<IngestionHistory> GetHistoryAsync(IngestionKind kind, int fileCount = 8, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var logs = kind == IngestionKind.Participants
            ? db.EtlImportLogs.Where(log => ParticipantTypes.Contains(log.RecordType))
            : db.EtlImportLogs.Where(log => log.RecordType == EtlRecordType.Hotel);

        // SSIS stamps every row of a file with the time that file's load started, so file and time identify a run.
        var runs = await logs
            .GroupBy(log => new { log.FileName, log.ProcessedAt })
            .OrderByDescending(run => run.Key.ProcessedAt)
            .ThenBy(run => run.Key.FileName)
            .Select(run => run.Key)
            .Take(fileCount)
            .ToListAsync(cancellationToken);
        var names = runs.Select(run => run.FileName).Distinct().ToList();
        var oldest = runs.Count == 0 ? DateTime.MaxValue : runs.Min(run => run.ProcessedAt);
        var rows = await logs
            .Where(log => names.Contains(log.FileName) && log.ProcessedAt >= oldest)
            .OrderBy(log => log.Id)
            .Select(log => new { log.FileName, log.ProcessedAt, log.HotelNameInserted, log.ParticipantNameInserted, log.RecordType, log.Status, log.Detail })
            .ToListAsync(cancellationToken);

        var files = runs
            .Select(run => new IngestedFile(
                run.FileName,
                run.ProcessedAt,
                [.. rows.Where(row => row.FileName == run.FileName && row.ProcessedAt == run.ProcessedAt)
                    .Select(row => new IngestedRow(
                        row.RecordType == EtlRecordType.Hotel ? row.HotelNameInserted : row.ParticipantNameInserted, row.Status, row.RecordType, row.Detail))]))
            .ToList();

        var location = inbox.LocationOf(kind);
        return new IngestionHistory(location, location is null ? [] : inbox.ListWaiting(kind), files);
    }

    public async Task<Result<string>> DropAsync(IngestionKind kind, ImportFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (inbox.LocationOf(kind) is not { } location)
        {
            return NoWatchFolder(kind);
        }

        if (!file.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation($"{file.Name} isn't a CSV file. The package only picks up .csv files.");
        }

        using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > IIngestionService.MaxFileSize)
        {
            return Error.Validation($"{file.Name} is over 1 MB, which is far more than an import file needs.");
        }

        // Read it the way the package will, so a file SSIS would choke on never reaches the folder.
        try
        {
            buffer.Position = 0;
            var rows = kind == IngestionKind.Participants
                ? await participantReader.CountRowsAsync(buffer, file.Name, cancellationToken)
                : (await hotelReader.ReadAsync(buffer, file.Name, cancellationToken)).Count;
            if (rows == 0)
            {
                return Error.Validation($"{file.Name} has a header but no {(kind == IngestionKind.Participants ? "rows" : "hotels")}.");
            }
        }
        catch (FormatException exception)
        {
            return Error.Validation(exception.Message);
        }

        try
        {
            var saved = await inbox.SaveAsync(kind, file.Name, WindowsLineEndings(buffer.ToArray()), cancellationToken);
            notifier.Publish(kind == IngestionKind.Participants ? DataArea.Participants : DataArea.Hotels);
            return saved;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogSaveFailed(logger, exception, file.Name, location);
            return Error.Validation($"The file couldn't be saved to the SSIS watch folder ({location}). Check the folder exists and the app may write to it.");
        }
    }

    public Result RemoveWaiting(IngestionKind kind, string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (inbox.LocationOf(kind) is not { } location)
        {
            return NoWatchFolder(kind);
        }

        try
        {
            if (!inbox.Remove(kind, fileName))
            {
                return Error.Conflict($"{fileName} isn't waiting any more. SSIS has picked it up, or someone else removed it.");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogRemoveFailed(logger, exception, fileName, location);
            return Error.Conflict($"{fileName} couldn't be removed from the SSIS watch folder. SSIS may be reading it right now, in which case it will be loaded.");
        }

        LogRemoved(logger, fileName, location);
        notifier.Publish(kind == IngestionKind.Participants ? DataArea.Participants : DataArea.Hotels);
        return Result.Success();
    }

    private static Error NoWatchFolder(IngestionKind kind) => Error.Validation(
        $"There's no SSIS watch folder set up. Set {(kind == IngestionKind.Participants ? "Ssis:ParticipantWatchFolder" : "Ssis:WatchFolder")} to the package's SourceFolder.");

    // The packages' flat file connections end rows with CR LF, so a file saved on a Mac or Linux gets them too.
    private static byte[] WindowsLineEndings(byte[] content)
    {
        var text = System.Text.Encoding.UTF8.GetString(content);
        var tidy = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);
        return tidy == text ? content : System.Text.Encoding.UTF8.GetBytes(tidy);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Couldn't save {FileName} to the SSIS watch folder {Folder}.")]
    private static partial void LogSaveFailed(ILogger logger, Exception exception, string fileName, string? folder);

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed {FileName} from the SSIS watch folder {Folder} before SSIS loaded it.")]
    private static partial void LogRemoved(ILogger logger, string fileName, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Couldn't remove {FileName} from the SSIS watch folder {Folder}.")]
    private static partial void LogRemoveFailed(ILogger logger, Exception exception, string fileName, string folder);
}
