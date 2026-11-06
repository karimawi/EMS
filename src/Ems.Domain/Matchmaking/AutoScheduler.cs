using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>A meeting the <see cref="AutoScheduler"/> is suggesting.</summary>
public sealed record PlannedMeeting(int InvestorId, int PresenterId, int SectorId, int SlotId, TimeRange Time);

/// <summary>Suggests a schedule for the whole event that fits in as many meetings as the rooms allow.</summary>
/// <remarks>
/// <para>
/// We go through the slot times in order. At each one, the free investors and presenters form a bipartite graph
/// (there's an edge when they share a sector they're both open to and haven't met yet), and Kuhn's augmenting-path
/// algorithm finds a maximum matching, capped at the number of rooms still open at that time.
/// </para>
/// <para>
/// Investors with the fewest meetings so far go first. The sets of investors that can be matched together form a
/// transversal matroid, so trying them greedily in that order gives the maximum matching that favours the
/// least-booked investors. In practice the meetings spread out instead of piling onto the same few people.
/// </para>
/// <para>
/// Going one slot time at a time is a heuristic. The best plan overall is a three-dimensional matching problem,
/// which is NP-hard. This one is optimal for each slot time and runs in O(T·I·E) for T slot times, I investors and
/// E candidate pairs.
/// </para>
/// </remarks>
public static class AutoScheduler
{
    /// <summary>Plans meetings on top of the agendas you pass in. It works on copies, so yours aren't touched.</summary>
    public static IReadOnlyList<PlannedMeeting> Plan(
        IEnumerable<ParticipantAgenda> investors,
        IEnumerable<ParticipantAgenda> presenters,
        IEnumerable<OpenSlot> openSlots)
    {
        ArgumentNullException.ThrowIfNull(investors);
        ArgumentNullException.ThrowIfNull(presenters);
        ArgumentNullException.ThrowIfNull(openSlots);

        var investorAgendas = investors.Select(agenda => agenda.Clone()).ToList();
        var presenterAgendas = presenters.Select(agenda => agenda.Clone()).ToList();
        var plan = new List<PlannedMeeting>();

        foreach (var hour in openSlots.GroupBy(slot => slot.Time).OrderBy(hour => hour.Key.Start))
        {
            var time = hour.Key;
            var rooms = new Queue<int>(hour.Select(slot => slot.SlotId).Order());

            foreach (var (investor, presenter, sectorId) in MatchAt(time, investorAgendas, presenterAgendas, rooms.Count))
            {
                investor.Add(new BookedMeeting(presenter.ParticipantId, sectorId, time));
                presenter.Add(new BookedMeeting(investor.ParticipantId, sectorId, time));
                plan.Add(new PlannedMeeting(investor.ParticipantId, presenter.ParticipantId, sectorId, rooms.Dequeue(), time));
            }
        }

        return plan;
    }

    /// <summary>The most investor-presenter pairs that can meet at this time, up to <paramref name="capacity"/> of them.</summary>
    private static List<Pairing> MatchAt(
        TimeRange time, List<ParticipantAgenda> investors, List<ParticipantAgenda> presenters, int capacity)
    {
        var freePresenters = presenters
            .Where(presenter => presenter.IsFreeDuring(time))
            .OrderBy(presenter => presenter.Meetings.Count)
            .ThenBy(presenter => presenter.ParticipantId)
            .ToList();

        var candidates = investors
            .Where(investor => investor.IsFreeDuring(time))
            .OrderBy(investor => investor.Meetings.Count)
            .ThenBy(investor => investor.ParticipantId)
            .Select(investor => new Candidate(investor, EdgesOf(investor, freePresenters, time)))
            .Where(candidate => candidate.Edges.Count > 0)
            .ToList();

        // holderOf[presenterId] is the index of the candidate that presenter is currently matched with.
        var holderOf = new Dictionary<int, int>();
        for (int index = 0, matched = 0; index < candidates.Count && matched < capacity; index++)
        {
            if (TryAugment(index, candidates, holderOf, visited: []))
            {
                matched++;
            }
        }

        return holderOf
            .OrderBy(match => match.Value)
            .Select(match =>
            {
                var candidate = candidates[match.Value];
                var edge = candidate.Edges.First(e => e.Presenter.ParticipantId == match.Key);
                return new Pairing(candidate.Investor, edge.Presenter, edge.SectorId);
            })
            .ToList();
    }

    private static List<Edge> EdgesOf(ParticipantAgenda investor, List<ParticipantAgenda> presenters, TimeRange time) =>
        presenters
            .Select(presenter => (presenter, sectorId: MeetingRules.FindCommonSector(investor, presenter, time)))
            .Where(pair => pair.sectorId.HasValue)
            .Select(pair => new Edge(pair.presenter, pair.sectorId!.Value))
            .ToList();

    /// <summary>
    /// Looks for an augmenting path starting at candidate <paramref name="index"/>. That's either a presenter nobody
    /// has yet, or one whose current investor can move over to another presenter (which we check recursively).
    /// </summary>
    private static bool TryAugment(int index, List<Candidate> candidates, Dictionary<int, int> holderOf, HashSet<int> visited)
    {
        foreach (var edge in candidates[index].Edges)
        {
            var presenterId = edge.Presenter.ParticipantId;
            if (!visited.Add(presenterId))
            {
                continue;
            }

            if (!holderOf.TryGetValue(presenterId, out var holder) || TryAugment(holder, candidates, holderOf, visited))
            {
                holderOf[presenterId] = index;
                return true;
            }
        }

        return false;
    }

    private sealed record Edge(ParticipantAgenda Presenter, int SectorId);

    private sealed record Candidate(ParticipantAgenda Investor, List<Edge> Edges);

    private sealed record Pairing(ParticipantAgenda Investor, ParticipantAgenda Presenter, int SectorId);
}
