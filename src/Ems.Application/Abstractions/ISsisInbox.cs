namespace Ems.Application.Abstractions;

/// <summary>Which SSIS import a file is for.</summary>
public enum IngestionKind
{
    /// <summary>HotelImport.dtsx: one line per hotel.</summary>
    Hotels,

    /// <summary>ParticipantImport.dtsx: one line per investor or presenter, sector, day and hours.</summary>
    Participants,
}

/// <summary>A CSV file waiting in an SSIS watch folder.</summary>
public sealed record InboxFile(string Name, long Size, DateTime ModifiedAtUtc);

/// <summary>
/// The folders the SSIS imports watch, one per package. Files dropped in one wait for that package's next run, which
/// loads them and moves them into an Archive folder next to them.
/// </summary>
public interface ISsisInbox
{
    /// <summary>Where the folder for <paramref name="kind"/> is, or <see langword="null"/> when none is set up.</summary>
    string? LocationOf(IngestionKind kind);

    /// <summary>The CSV files still in the folder, which SSIS hasn't processed yet. Oldest first.</summary>
    IReadOnlyList<InboxFile> ListWaiting(IngestionKind kind);

    /// <summary>Saves a file under its own name, or a numbered one if that's taken, and returns the name it got.</summary>
    Task<string> SaveAsync(IngestionKind kind, string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a CSV file that's still waiting, so the package never loads it. <see langword="false"/> when no file of
    /// that name is waiting: SSIS has picked it up already, or it was never there.
    /// </summary>
    bool Remove(IngestionKind kind, string fileName);
}
