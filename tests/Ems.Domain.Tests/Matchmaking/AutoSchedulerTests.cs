using Ems.Domain.Matchmaking;
using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Agendas;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Matchmaking;

public sealed class AutoSchedulerTests
{
    [Fact]
    public void Re_routes_earlier_matches_to_reach_a_maximum_matching()
    {
        // Investor 1 could take either presenter, but investor 2 can only take presenter 10. A naive greedy pass
        // gives presenter 10 to investor 1 and leaves investor 2 with nobody. The augmenting path moves investor 1
        // over to presenter 11, so both get a meeting.
        var flexible = Open(1, Window(Finance, 9, 12), Window(IT, 9, 12));
        var financeOnly = Open(2, Window(Finance, 9, 12));
        var financePresenter = Open(10, Window(Finance, 9, 12));
        var itPresenter = Open(11, Window(IT, 9, 12));

        var plan = AutoScheduler.Plan([flexible, financeOnly], [financePresenter, itPresenter], [new(1, Hour(9)), new(2, Hour(9))]);

        Assert.Equal(
            [(1, 11, IT), (2, 10, Finance)],
            plan.Select(m => (m.InvestorId, m.PresenterId, m.SectorId)).Order());
    }

    [Fact]
    public void Books_no_more_meetings_than_there_are_rooms()
    {
        var investors = Enumerable.Range(1, 3).Select(id => Open(id, Window(Finance, 9, 10))).ToList();
        var presenters = Enumerable.Range(10, 3).Select(id => Open(id, Window(Finance, 9, 10))).ToList();

        var plan = AutoScheduler.Plan(investors, presenters, [new(1, Hour(9)), new(2, Hour(9))]);

        Assert.Equal(2, plan.Count);
        Assert.Equal([1, 2], plan.Select(m => m.SlotId).Order());
    }

    [Fact]
    public void Never_double_books_and_pairs_each_investor_and_presenter_once()
    {
        var investors = new[] { Open(1, Window(Finance, 9, 12)), Open(2, Window(Finance, 9, 12)) };
        var presenters = new[] { Open(10, Window(Finance, 9, 12)), Open(11, Window(Finance, 9, 12)) };
        var slots = new OpenSlot[] { new(1, Hour(9)), new(2, Hour(9)), new(3, Hour(10)), new(4, Hour(10)), new(5, Hour(11)) };

        var plan = AutoScheduler.Plan(investors, presenters, slots);

        Assert.Equal(4, plan.Count);
        Assert.Equal(4, plan.Select(m => (m.InvestorId, m.PresenterId)).Distinct().Count());
        Assert.All(plan.GroupBy(m => m.Time), hour =>
        {
            Assert.Equal(hour.Count(), hour.Select(m => m.InvestorId).Distinct().Count());
            Assert.Equal(hour.Count(), hour.Select(m => m.PresenterId).Distinct().Count());
        });
    }

    [Fact]
    public void Favours_the_investor_with_the_fewest_meetings_when_rooms_are_scarce()
    {
        var alreadyBusy = Booked(1, [Window(Finance, 9, 12)], new BookedMeeting(99, Finance, Hour(11)));
        var notYetBooked = Open(2, Window(Finance, 9, 12));

        var plan = AutoScheduler.Plan([alreadyBusy, notYetBooked], [Open(10, Window(Finance, 9, 12))], [new(1, Hour(9))]);

        Assert.Equal(2, Assert.Single(plan).InvestorId);
    }

    [Fact]
    public void Respects_existing_meetings_and_leaves_the_input_agendas_untouched()
    {
        var investor = Booked(1, [Window(Finance, 9, 11)], new BookedMeeting(99, Finance, Hour(9)));
        var presenter = Open(10, Window(Finance, 9, 11));

        var plan = AutoScheduler.Plan([investor], [presenter], [new(1, Hour(9)), new(2, Hour(10))]);

        Assert.Equal(Hour(10), Assert.Single(plan).Time);
        Assert.Single(investor.Meetings);
        Assert.Empty(presenter.Meetings);
    }

    [Fact]
    public void Handles_slots_that_overlap_without_starting_together()
    {
        var plan = AutoScheduler.Plan(
            [Open(1, Window(Finance, 9, 12))],
            [Open(10, Window(Finance, 9, 12)), Open(11, Window(Finance, 9, 12))],
            [new(1, Hour(9)), new(2, Hour(9, 30))]);

        Assert.Equal(Hour(9), Assert.Single(plan).Time);
    }
}
