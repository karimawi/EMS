using System.Globalization;

namespace Ems.Domain.Scheduling;

/// <summary>One clock format for the whole system, so messages, screens and exports read the same.</summary>
public static class TimeFormatting
{
    private const string DisplayFormat = "h:mm tt";

    /// <summary>Formats a time as "1:00 PM".</summary>
    public static string ToDisplayString(this TimeOnly time) => time.ToString(DisplayFormat, CultureInfo.InvariantCulture);
}
