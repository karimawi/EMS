namespace Ems.Application.Abstractions;

/// <summary>One line of a hotel CSV file, exactly as it was written. The import use case does the validating.</summary>
public sealed record HotelCsvRow(
    string FileName,
    int LineNumber,
    string? Name,
    string? City,
    string? Address,
    string? Phone,
    string? Email,
    string? StarRating);

/// <summary>Reads the hotel CSV format we share with the SSIS package (Name,City,Address,Phone,Email,StarRating).</summary>
public interface IHotelCsvReader
{
    /// <exception cref="FormatException">The file isn't a hotel CSV we can read, for example because the header is missing.</exception>
    Task<IReadOnlyList<HotelCsvRow>> ReadAsync(Stream content, string fileName, CancellationToken cancellationToken = default);
}
