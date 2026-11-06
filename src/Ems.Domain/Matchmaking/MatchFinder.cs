using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>An hour an investor could book, with the presenters who'd fit and the room slots still open then.</summary>
public sealed record MeetingOption(TimeRange Time, IReadOnlyList<int> PresenterIds, IReadOnlyList<int> SlotIds);

/// <summary>Finds every hour when one investor could meet a presenter about a given sector.</summary>
public static class MatchFinder
{
    /// <summary>Lists the hours that can be booked, earliest first.</summary>
    /// <remarks>
    /// We only look at times that have an open room slot, since a meeting needs a room. An hour counts when the
    /// investor is free and open to the sector, and at least one presenter passes <see cref="MeetingRules"/> too.
    /// It's O(T·P·(W+M)) for T distinct slot times, P presenters, and W windows and M meetings per participant.
    /// That's nothing at the size of an event, and it keeps all the rules in one place you can actually read.
    /// </remarks>
    public static IReadOnlyList<MeetingOption> FindOptions(
        ParticipantAgenda investor,
        int sectorId,
        IReadOnlyCollection<ParticipantAgenda> presenters,
        IEnumerable<OpenSlot> openSlots)
    {
        ArgumentNullException.ThrowIfNull(investor);
        ArgumentNullException.ThrowIfNull(presenters);
        ArgumentNullException.ThrowIfNull(openSlots);

        return openSlots
            .GroupBy(slot => slot.Time)
            .Where(hour => investor.IsOpenTo(sectorId, hour.Key) && investor.IsFreeDuring(hour.Key))
            .Select(hour => new MeetingOption(
                hour.Key,
                [.. presenters
                    .Where(presenter => MeetingRules.CanMeet(investor, presenter, sectorId, hour.Key))
                    .Select(presenter => presenter.ParticipantId)],
                [.. hour.Select(slot => slot.SlotId).Order()]))
            .Where(option => option.PresenterIds.Count > 0)
            .OrderBy(option => option.Time.Start)
            .ToList();
    }

    /// <summary>
    /// The presenters who offer the sector but can't meet the investor at any open hour, each with the reason. It's the
    /// other half of <see cref="FindOptions"/>: every presenter in the sector turns up in exactly one of the two.
    /// </summary>
    public static IReadOnlyList<MissedMatch> ExplainMisses(
        ParticipantAgenda investor,
        int sectorId,
        IReadOnlyCollection<ParticipantAgenda> presenters,
        IEnumerable<OpenSlot> openSlots)
    {
        ArgumentNullException.ThrowIfNull(investor);
        ArgumentNullException.ThrowIfNull(presenters);
        ArgumentNullException.ThrowIfNull(openSlots);

        var openTimes = openSlots.Select(slot => slot.Time).Distinct().OrderBy(time => time.Start).ToList();
        var misses = new List<MissedMatch>();
        foreach (var presenter in presenters)
        {
            if (investor.Meetings.FirstOrDefault(meeting => meeting.CounterpartId == presenter.ParticipantId) is { } meeting)
            {
                misses.Add(new MissedMatch(presenter.ParticipantId, MissReason.AlreadyMeeting, [], [new HourConflict(meeting.Time, MeetingConflict.AlreadyMeeting)]));
                continue;
            }

            var shared = SharedTime(investor, presenter, sectorId);
            var conflicts = new List<HourConflict>();
            var canMeet = false;
            foreach (var time in openTimes.Where(time => shared.Any(range => range.Contains(time))))
            {
                if (MeetingRules.FindConflict(investor, presenter, sectorId, time) is not { } conflict)
                {
                    canMeet = true;
                    break;
                }

                conflicts.Add(new HourConflict(time, conflict));
            }

            if (!canMeet)
            {
                var reason = shared.Count == 0 ? MissReason.NoSharedHours : conflicts.Count == 0 ? MissReason.NoFreeRoom : MissReason.Busy;
                misses.Add(new MissedMatch(presenter.ParticipantId, reason, shared, conflicts));
            }
        }

        return misses;
    }

    // Where the two of them are open to the sector at the same time, for at least as long as a meeting.
    private static List<TimeRange> SharedTime(ParticipantAgenda investor, ParticipantAgenda presenter, int sectorId) =>
    [
        .. from mine in investor.Windows.Where(window => window.SectorId == sectorId)
           from theirs in presenter.Windows.Where(window => window.SectorId == sectorId)
           let overlap = mine.Time.Intersect(theirs.Time)
           where overlap?.Duration >= MeetingPolicy.Duration
           orderby overlap!.Value.Start
           select overlap!.Value,
    ];
}
