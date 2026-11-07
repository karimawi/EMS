using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Ems.Application.Abstractions;

namespace Ems.Infrastructure.Import;

/// <summary>Checks investor and presenter CSV files with CsvHelper, the same RFC 4180 rules the SSIS flat file source uses.</summary>
internal sealed class CsvParticipantReader : IParticipantCsvReader
{
    private static readonly CsvConfiguration Configuration = new(CultureInfo.InvariantCulture)
    {
        TrimOptions = TrimOptions.Trim,
        MissingFieldFound = null,
        HeaderValidated = null,
        IgnoreBlankLines = true,
        DetectColumnCountChanges = false,
    };

    public async Task<int> CountRowsAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        using var reader = new StreamReader(content, leaveOpen: true);
        using var csv = new CsvReader(reader, Configuration);
        try
        {
            if (!await csv.ReadAsync() || !csv.ReadHeader() || csv.HeaderRecord is not { } header)
            {
                throw new FormatException($"{fileName} is empty.");
            }

            var expected = IParticipantCsvReader.Header;
            if (!header.Select(column => column.Trim()).SequenceEqual(expected, StringComparer.OrdinalIgnoreCase))
            {
                throw new FormatException(
                    $"{fileName} needs exactly these columns, in this order: {string.Join(",", expected)}. SSIS reads them by position.");
            }

            var rows = 0;
            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (csv.Parser.Count != expected.Count)
                {
                    throw new FormatException(
                        $"Line {csv.Parser.RawRow} of {fileName} has {csv.Parser.Count} values instead of {expected.Count}. Quote any value with a comma in it.");
                }

                rows++;
            }

            return rows;
        }
        catch (CsvHelperException exception)
        {
            throw new FormatException($"{fileName} could not be read: {exception.Message}", exception);
        }
    }
}
