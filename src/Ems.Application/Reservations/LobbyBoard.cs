using Ems.Domain.Reservations;

namespace Ems.Application.Reservations;

/// <summary>What a hotel's lobby screen shows at a given moment, like a departures board.</summary>
/// <param name="Now">The meetings going on right now.</param>
/// <param name="NextStart">When the next meetings start, if there are any more today.</param>
/// <param name="Next">The meetings starting then.</param>
/// <param name="Later">Everything after that.</param>
public sealed record LobbyBoard(
    IReadOnlyList<MeetingSummary> Now, TimeOnly? NextStart, IReadOnlyList<MeetingSummary> Next, IReadOnlyList<MeetingSummary> Later)
{
    /// <summary>Sorts a hotel's confirmed meetings into now, next and later. Meetings that have finished drop off.</summary>
    public static LobbyBoard At(IEnumerable<MeetingSummary> meetings, TimeOnly now)
    {
        ArgumentNullException.ThrowIfNull(meetings);

        var confirmed = meetings
            .Where(meeting => meeting.Status == ReservationStatus.Confirmed)
            .OrderBy(meeting => meeting.Time.Start)
            .ThenBy(meeting => meeting.RoomName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var nextStart = confirmed.Where(meeting => meeting.Time.Start > now).Select(meeting => (TimeOnly?)meeting.Time.Start).FirstOrDefault();

        return new LobbyBoard(
            [.. confirmed.Where(meeting => meeting.Time.Start <= now && now < meeting.Time.End)],
            nextStart,
            [.. confirmed.Where(meeting => meeting.Time.Start == nextStart)],
            [.. confirmed.Where(meeting => meeting.Time.Start > nextStart)]);
    }
}
