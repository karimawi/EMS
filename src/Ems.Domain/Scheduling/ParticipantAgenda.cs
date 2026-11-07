using Ems.Domain.Common;

namespace Ems.Domain.Scheduling;

/// <summary>
/// Everything the scheduler needs to know about one participant: which sectors and times they're open to, and the
/// meetings they already have.
/// </summary>
public sealed class ParticipantAgenda
{
    private readonly List<BookedMeeting> _meetings;

    public ParticipantAgenda(int participantId, IEnumerable<SectorWindow> windows, IEnumerable<BookedMeeting> meetings)
    {
        ParticipantId = participantId;
        Windows = [.. windows];
        _meetings = [.. meetings];
    }

    public int ParticipantId { get; }

    public IReadOnlyList<SectorWindow> Windows { get; }

    public IReadOnlyList<BookedMeeting> Meetings => _meetings;

    public bool IsOpenTo(int sectorId, TimeRange time) => Windows.Any(window => window.Covers(sectorId, time));

    public IEnumerable<int> SectorsOpenAt(TimeRange time) =>
        Windows.Where(window => window.Time.Contains(time)).Select(window => window.SectorId).Distinct();

    public bool IsFreeDuring(TimeRange time) => !_meetings.Exists(meeting => meeting.Time.Overlaps(time));

    public bool IsMeeting(int counterpartId) => _meetings.Exists(meeting => meeting.CounterpartId == counterpartId);

    /// <summary>Adds a meeting so that later scheduling decisions take it into account.</summary>
    public void Add(BookedMeeting meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        if (!IsFreeDuring(meeting.Time))
        {
            throw new DomainException($"Participant #{ParticipantId} already has a meeting overlapping {meeting.Time}.");
        }

        _meetings.Add(meeting);
    }

    /// <summary>A separate copy, so a planner can try things out without touching the caller's agenda.</summary>
    public ParticipantAgenda Clone() => new(ParticipantId, Windows, _meetings);

    /// <summary>
    /// A copy without the meeting with <paramref name="counterpartId"/> at <paramref name="time"/>. Moving a meeting
    /// checks the new time against everything else they have on, so the meeting itself mustn't get in the way.
    /// </summary>
    public ParticipantAgenda Without(int counterpartId, TimeRange time) =>
        new(ParticipantId, Windows, _meetings.Where(meeting => meeting.CounterpartId != counterpartId || meeting.Time != time));
}
