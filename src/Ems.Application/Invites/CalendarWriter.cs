using System.Globalization;
using System.Text;
using Ems.Application.Reservations;

namespace Ems.Application.Invites;

/// <summary>Writes meetings as an iCalendar file (RFC 5545), which Outlook, Google Calendar and phones all open.</summary>
internal static class CalendarWriter
{
    private const int MaxLineBytes = 75;

    public static string Write(IEnumerable<MeetingSummary> meetings, EventCalendar calendar, DateTime stampUtc)
    {
        var lines = new List<string>
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//EFG Holding//EFG Events//EN",
            "CALSCALE:GREGORIAN",
            "METHOD:PUBLISH",
            $"X-WR-CALNAME:{Escape(calendar.Options.Name)}",
        };

        foreach (var meeting in meetings)
        {
            // Times go out in UTC, so the file doesn't need to describe the time zone and every calendar agrees on it.
            lines.AddRange(
            [
                "BEGIN:VEVENT",
                $"UID:meeting-{meeting.Id.ToString(CultureInfo.InvariantCulture)}@efg-events",
                $"DTSTAMP:{Stamp(stampUtc)}",
                $"DTSTART:{Stamp(calendar.ToUtc(meeting.Time.Day, meeting.Time.Start))}",
                $"DTEND:{Stamp(calendar.ToUtc(meeting.Time.Day, meeting.Time.End))}",
                $"SUMMARY:{Escape($"{meeting.InvestorName} meets {meeting.PresenterName}")}",
                $"LOCATION:{Escape($"{meeting.RoomName}, {meeting.HotelName}")}",
                $"DESCRIPTION:{Escape(Describe(meeting, calendar))}",
                "STATUS:CONFIRMED",
                "END:VEVENT",
            ]);
        }

        lines.Add("END:VCALENDAR");

        var text = new StringBuilder();
        foreach (var line in lines)
        {
            Fold(text, line);
        }

        return text.ToString();
    }

    private static string Describe(MeetingSummary meeting, EventCalendar calendar) => string.Join('\n',
    [
        $"{meeting.SectorName} meeting at {calendar.Options.Name}.",
        $"Investor: {meeting.InvestorName}, {calendar.Phone(meeting.InvestorMobile)}",
        $"Presenter: {meeting.PresenterName}, {calendar.Phone(meeting.PresenterMobile)}",
        .. meeting.Notes is { Length: > 0 } notes ? [$"Notes: {notes}"] : Array.Empty<string>(),
    ]);

    private static string Stamp(DateTime utc) => utc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    // Backslashes, semicolons, commas and line breaks all need escaping inside a text value.
    private static string Escape(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace(";", "\\;", StringComparison.Ordinal)
        .Replace(",", "\\,", StringComparison.Ordinal)
        .Replace("\r\n", "\\n", StringComparison.Ordinal)
        .Replace("\n", "\\n", StringComparison.Ordinal);

    // A line can be 75 bytes at most, so a longer one carries on in lines that start with a space. Splitting in the
    // middle of a character would corrupt it, so we go a whole character at a time.
    private static void Fold(StringBuilder text, string line)
    {
        var used = 0;
        foreach (var character in line.EnumerateRunes())
        {
            if (used + character.Utf8SequenceLength > MaxLineBytes)
            {
                text.Append("\r\n ");
                used = 1;
            }

            text.Append(character.ToString());
            used += character.Utf8SequenceLength;
        }

        text.Append("\r\n");
    }
}
