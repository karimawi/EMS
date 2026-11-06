using System.Text;

namespace Ems.Web.Services;

/// <summary>Builds RFC 4180 CSV files that open cleanly in Excel and can't sneak spreadsheet formulas in.</summary>
public static class CsvDocument
{
    // OWASP's "CSV injection". Spreadsheet apps treat a cell that starts with any of these as a formula.
    private static readonly char[] FormulaTriggers = ['=', '+', '-', '@', '\t', '\r'];

    private static readonly char[] NeedsQuoting = ['"', ',', '\r', '\n'];

    public static byte[] Build(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var csv = new StringBuilder();
        AppendRow(csv, headers);
        foreach (var row in rows)
        {
            AppendRow(csv, row);
        }

        // The byte-order mark is what makes Excel read the file as UTF-8 instead of the local code page.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    private static void AppendRow(StringBuilder csv, IEnumerable<string?> cells) =>
        csv.AppendJoin(',', cells.Select(Escape)).Append("\r\n");

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var safe = FormulaTriggers.Contains(value[0]) ? "'" + value : value;
        return safe.IndexOfAny(NeedsQuoting) >= 0 ? $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : safe;
    }
}
