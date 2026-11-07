namespace Ems.Application.Abstractions;

/// <summary>A CSV file waiting in the SSIS watch folder.</summary>
public sealed record InboxFile(string Name, long Size, DateTime ModifiedAtUtc);

/// <summary>
/// The folder the SSIS hotel import watches. Files dropped here wait for the package's next run, which loads them and
/// moves them into an Archive folder next to them.
/// </summary>
public interface ISsisInbox
{
    /// <summary>Where the folder is, or <see langword="null"/> when none is set up.</summary>
    string? Location { get; }

    /// <summary>The CSV files still in the folder, which SSIS hasn't processed yet. Oldest first.</summary>
    IReadOnlyList<InboxFile> ListWaiting();

    /// <summary>Saves a file under its own name, or a numbered one if that's taken, and returns the name it got.</summary>
    Task<string> SaveAsync(string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default);
}
