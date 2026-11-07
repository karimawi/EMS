using Ems.Domain.Reservations;

namespace Ems.Application.Reservations;

/// <summary>What a hotel's lobby screen shows at a given moment, like a departures board.</summary>
/// <param name="Now">The meetings going on right now.</param>
/// <param name="NextDay">The day of the next meetings, if there are any more. It's today until today's are over.</param>
/// <param name="NextStart">When the next meetings start, if there are any more.</param>
/// <param name="Next">The meetings starting then.</param>
/// <param name="Later">The rest of that day's meetings.</param>
public sealed record LobbyBoard(
    IReadOnlyList<MeetingSummary> Now,
    DateOnly? NextDay,
    TimeOnly? NextStart,
    IReadOnlyList<MeetingSummary> Next,
    IReadOnlyList<MeetingSummary> Later)
{
    /// <summary>
    /// Sorts a hotel's confirmed meetings into now, next and later. Meetings that have finished drop off, and once a
    /// day's meetings are over the board moves on to the next day of the event.
    /// </summary>
    public static LobbyBoard At(IEnumerable<MeetingSummary> meetings, DateOnly today, TimeOnly now)
    {
        ArgumentNullException.ThrowIfNull(meetings);

        var confirmed = meetings
            .Where(meeting => meeting.Status == ReservationStatus.Confirmed)
            .OrderBy(meeting => meeting.Time)
            .ThenBy(meeting => meeting.RoomName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var upcoming = confirmed
            .Where(meeting => meeting.Time.Day > today || (meeting.Time.Day == today && meeting.Time.Start > now))
            .ToList();
        var first = upcoming.FirstOrDefault()?.Time;
        var nextDay = upcoming.Where(meeting => meeting.Time.Day == first?.Day).ToList();

        return new LobbyBoard(
            [.. confirmed.Where(meeting => meeting.Time.Day == today && meeting.Time.Start <= now && now < meeting.Time.End)],
            first?.Day,
            first?.Start,
            [.. nextDay.Where(meeting => meeting.Time.Start == first?.Start)],
            [.. nextDay.Where(meeting => meeting.Time.Start > first?.Start)]);
    }
}
