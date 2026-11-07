using System.Globalization;

namespace Ems.Domain.Scheduling;

/// <summary>One clock format for the whole app, so messages, screens and exports all match.</summary>
public static class TimeFormatting
{
    private const string DisplayFormat = "h:mm tt";

    /// <summary>Formats a time like "1:00 PM".</summary>
    public static string ToDisplayString(this TimeOnly time) => time.ToString(DisplayFormat, CultureInfo.InvariantCulture);

    /// <summary>Formats a day short, like "Sat 7 Nov", for tables, chips and badges.</summary>
    public static string ToDisplayString(this DateOnly day) => day.ToString("ddd d MMM", CultureInfo.InvariantCulture);

    /// <summary>Formats a day in full, like "Saturday 7 November", for headings and messages.</summary>
    public static string ToLongDisplayString(this DateOnly day) => day.ToString("dddd d MMMM", CultureInfo.InvariantCulture);

    /// <summary>A range with its day, like "Sat 7 Nov, 1:00 PM – 2:00 PM".</summary>
    public static string ToDisplayStringWithDay(this TimeRange time) => $"{time.Day.ToDisplayString()}, {time}";
}
