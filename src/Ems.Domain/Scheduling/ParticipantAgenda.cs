using Ems.Domain.Common;

namespace Ems.Domain.Scheduling;

/// <summary>
/// Everything the scheduler needs to know about one participant: the sectors and times they are open to,
/// and the meetings they already have.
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

    /// <summary>Adds a meeting, so later scheduling decisions see it.</summary>
    public void Add(BookedMeeting meeting)
    {
        ArgumentNullException.ThrowIfNull(meeting);
        if (!IsFreeDuring(meeting.Time))
        {
            throw new DomainException($"Participant #{ParticipantId} already has a meeting overlapping {meeting.Time}.");
        }

        _meetings.Add(meeting);
    }

    /// <summary>An independent copy, so planners can explore without changing the caller's agenda.</summary>
    public ParticipantAgenda Clone() => new(ParticipantId, Windows, _meetings);
}
