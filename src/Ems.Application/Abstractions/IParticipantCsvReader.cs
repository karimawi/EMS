namespace Ems.Application.Abstractions;

/// <summary>
/// Checks the shape of an investor and presenter CSV file: the SSIS package reads its columns by position, so the
/// header has to be exactly <see cref="Header"/>. The values themselves are the database's job to check, so that every
/// bad one is logged with a reason instead of stopping the file.
/// </summary>
public interface IParticipantCsvReader
{
    /// <summary>The columns, in the order the package reads them.</summary>
    static readonly IReadOnlyList<string> Header = ["Role", "Name", "Mobile", "Email", "Website", "Sector", "Day", "From", "To"];

    /// <summary>How many rows the file has under its header.</summary>
    /// <exception cref="FormatException">The file isn't an investor and presenter CSV the package can load.</exception>
    Task<int> CountRowsAsync(Stream content, string fileName, CancellationToken cancellationToken = default);
}
