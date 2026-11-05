using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>A bookable hour for an investor: the presenters who fit and the open room slots at that time.</summary>
public sealed record MeetingOption(TimeRange Time, IReadOnlyList<int> PresenterIds, IReadOnlyList<int> SlotIds);

/// <summary>Finds every hour at which one investor can meet a presenter about one sector.</summary>
public static class MatchFinder
{
    /// <summary>Lists the bookable hours, earliest first.</summary>
    /// <remarks>
    /// Candidate hours come from the open room slots, because a meeting needs a room. An hour qualifies when the
    /// investor is open to the sector and free, and at least one presenter passes <see cref="MeetingRules"/> as well.
    /// The cost is O(T·P·(W+M)) for T distinct slot times, P presenters, W windows and M meetings per participant:
    /// negligible at event scale, and it keeps the rules in one readable place.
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
}
