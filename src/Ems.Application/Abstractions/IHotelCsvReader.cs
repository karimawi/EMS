namespace Ems.Application.Abstractions;

/// <summary>One data line of a hotel CSV file, exactly as written; validation happens in the import use case.</summary>
public sealed record HotelCsvRow(
    string FileName,
    int LineNumber,
    string? Name,
    string? City,
    string? Address,
    string? Phone,
    string? Email,
    string? StarRating);

/// <summary>Parses the hotel CSV format shared with the SSIS package: Name,City,Address,Phone,Email,StarRating.</summary>
public interface IHotelCsvReader
{
    /// <exception cref="FormatException">The file is not a readable hotel CSV (for example, the header is missing).</exception>
    Task<IReadOnlyList<HotelCsvRow>> ReadAsync(Stream content, string fileName, CancellationToken cancellationToken = default);
}
