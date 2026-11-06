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
}
