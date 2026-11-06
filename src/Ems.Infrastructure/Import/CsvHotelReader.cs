using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Ems.Application.Abstractions;

namespace Ems.Infrastructure.Import;

/// <summary>Reads hotel CSV files with CsvHelper. Quoting follows RFC 4180, headers ignore case, and the extra columns are optional.</summary>
internal sealed class CsvHotelReader : IHotelCsvReader
{
    private static readonly string[] RequiredColumns = ["Name", "City"];

    private static readonly CsvConfiguration Configuration = new(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.Trim().ToUpperInvariant(),
        TrimOptions = TrimOptions.Trim,
        MissingFieldFound = null,
        HeaderValidated = null,
        IgnoreBlankLines = true,
    };

    public async Task<IReadOnlyList<HotelCsvRow>> ReadAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        using var reader = new StreamReader(content, leaveOpen: true);
        using var csv = new CsvReader(reader, Configuration);

        try
        {
            if (!await csv.ReadAsync() || !csv.ReadHeader())
            {
                throw new FormatException($"{fileName} is empty.");
            }

            var headers = csv.HeaderRecord ?? [];
            var missing = RequiredColumns.Where(column => !headers.Contains(column, StringComparer.OrdinalIgnoreCase)).ToList();
            if (missing.Count > 0)
            {
                throw new FormatException($"{fileName} is missing the column(s) {string.Join(", ", missing)}.");
            }

            var rows = new List<HotelCsvRow>();
            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                rows.Add(new HotelCsvRow(
                    fileName,
                    csv.Parser.RawRow,
                    Field(csv, "Name"),
                    Field(csv, "City"),
                    Field(csv, "Address"),
                    Field(csv, "Phone"),
                    Field(csv, "Email"),
                    Field(csv, "StarRating")));
            }

            return rows;
        }
        catch (CsvHelperException exception)
        {
            throw new FormatException($"{fileName} could not be read: {exception.Message}", exception);
        }
    }

    private static string? Field(CsvReader csv, string column) =>
        csv.TryGetField<string>(column, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
}
