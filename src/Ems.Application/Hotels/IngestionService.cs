using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Hotels;

/// <summary>One row of a file, as SSIS logged it.</summary>
public sealed record IngestedRow(string? HotelName, EtlImportStatus Status);

/// <summary>One file in one SSIS run, with what happened to each of its rows.</summary>
public sealed record IngestedFile(string FileName, DateTime ProcessedAtUtc, IReadOnlyList<IngestedRow> Rows)
{
    public int Count(EtlImportStatus status) => Rows.Count(row => row.Status == status);
}

/// <summary>The SSIS side of hotel imports: what's waiting in the watch folder, and what the package has loaded.</summary>
public sealed record IngestionHistory(string? InboxLocation, IReadOnlyList<InboxFile> Waiting, IReadOnlyList<IngestedFile> Files)
{
    public bool HasInbox => InboxLocation is not null;
}

/// <summary>
/// Hands CSV files to the SSIS hotel import and shows what it did with them. The package does the loading; this side
/// checks a file before it goes in the watch folder, and reads <c>dbo.ETL_ImportLogs</c> back.
/// </summary>
public interface IIngestionService
{
    /// <summary>Hotel files are a few lines each. Anything bigger than this isn't one.</summary>
    const int MaxFileSize = 1024 * 1024;

    /// <summary>The files waiting for SSIS, and the most recent files it processed, newest first.</summary>
    Task<IngestionHistory> GetHistoryAsync(int fileCount = 8, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks the file reads as a hotel CSV, then puts it in the watch folder. The result is the name it was saved
    /// under, which differs from the original when a file of that name is still waiting.
    /// </summary>
    Task<Result<string>> DropAsync(ImportFile file, CancellationToken cancellationToken = default);
}

internal sealed partial class IngestionService(
    IEmsDbContextFactory dbFactory,
    ISsisInbox inbox,
    IHotelCsvReader reader,
    IChangeNotifier notifier,
    ILogger<IngestionService> logger) : IIngestionService
{
    public async Task<IngestionHistory> GetHistoryAsync(int fileCount = 8, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);

        // SSIS stamps every row of a file with the time that file's load started, so file and time identify a run.
        var runs = await db.EtlImportLogs
            .GroupBy(log => new { log.FileName, log.ProcessedAt })
            .OrderByDescending(run => run.Key.ProcessedAt)
            .ThenBy(run => run.Key.FileName)
            .Select(run => run.Key)
            .Take(fileCount)
            .ToListAsync(cancellationToken);
        var names = runs.Select(run => run.FileName).Distinct().ToList();
        var oldest = runs.Count == 0 ? DateTime.MaxValue : runs.Min(run => run.ProcessedAt);
        var rows = await db.EtlImportLogs
            .Where(log => names.Contains(log.FileName) && log.ProcessedAt >= oldest)
            .OrderBy(log => log.Id)
            .Select(log => new { log.FileName, log.ProcessedAt, log.HotelNameInserted, log.Status })
            .ToListAsync(cancellationToken);

        var files = runs
            .Select(run => new IngestedFile(
                run.FileName,
                run.ProcessedAt,
                [.. rows.Where(row => row.FileName == run.FileName && row.ProcessedAt == run.ProcessedAt)
                    .Select(row => new IngestedRow(row.HotelNameInserted, row.Status))]))
            .ToList();

        return new IngestionHistory(inbox.Location, inbox.Location is null ? [] : inbox.ListWaiting(), files);
    }

    public async Task<Result<string>> DropAsync(ImportFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (inbox.Location is null)
        {
            return Error.Validation("There's no SSIS watch folder set up. Set Ssis:WatchFolder to the package's SourceFolder.");
        }

        if (!file.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation($"{file.Name} isn't a CSV file. The package only picks up .csv files.");
        }

        using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length > IIngestionService.MaxFileSize)
        {
            return Error.Validation($"{file.Name} is over 1 MB, which is far more than a hotel list needs.");
        }

        // Read it the way the package will, so a file SSIS would choke on never reaches the folder.
        try
        {
            buffer.Position = 0;
            var rows = await reader.ReadAsync(buffer, file.Name, cancellationToken);
            if (rows.Count == 0)
            {
                return Error.Validation($"{file.Name} has a header but no hotels.");
            }
        }
        catch (FormatException exception)
        {
            return Error.Validation(exception.Message);
        }

        try
        {
            var saved = await inbox.SaveAsync(file.Name, buffer.ToArray(), cancellationToken);
            notifier.Publish(DataArea.Hotels);
            return saved;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogSaveFailed(logger, exception, file.Name, inbox.Location);
            return Error.Validation($"The file couldn't be saved to the SSIS watch folder ({inbox.Location}). Check the folder exists and the app may write to it.");
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Couldn't save {FileName} to the SSIS watch folder {Folder}.")]
    private static partial void LogSaveFailed(ILogger logger, Exception exception, string fileName, string? folder);
}
