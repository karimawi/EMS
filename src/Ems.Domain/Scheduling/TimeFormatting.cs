using System.Globalization;

namespace Ems.Domain.Scheduling;

/// <summary>One clock format for the whole app, so messages, screens and exports all match.</summary>
public static class TimeFormatting
{
    private const string DisplayFormat = "h:mm tt";

    /// <summary>Formats a time like "1:00 PM".</summary>
    public static string ToDisplayString(this TimeOnly time) => time.ToString(DisplayFormat, CultureInfo.InvariantCulture);
}
