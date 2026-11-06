using Ems.Domain.Matchmaking;
using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Agendas;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Matchmaking;

public sealed class MatchFinderTests
{
    /// <summary>Hilton from the brief. Room 1 has slots at 1, 2 and 3 PM, and room 2 at 1 and 3 PM.</summary>
    private static readonly OpenSlot[] HiltonSlots =
    [
        new(11, Hour(13)), new(12, Hour(14)), new(13, Hour(15)),
        new(21, Hour(13)), new(23, Hour(15)),
    ];

    [Fact]
    public void Offers_every_hour_that_has_a_free_room_and_a_matching_presenter()
    {
        var options = MatchFinder.FindOptions(Cib(), Restaurants, [Oltob()], HiltonSlots);

        Assert.Equal([Hour(13), Hour(14), Hour(15)], options.Select(option => option.Time));
        Assert.All(options, option => Assert.Equal([200], option.PresenterIds));
        Assert.Equal([11, 21], options[0].SlotIds);
        Assert.Equal([12], options[1].SlotIds);
        Assert.Equal([13, 23], options[2].SlotIds);
    }

    [Fact]
    public void Skips_hours_when_the_investor_is_already_booked()
    {
        var investor = Cib(meetings: new BookedMeeting(300, Finance, Hour(14)));

        var options = MatchFinder.FindOptions(investor, Restaurants, [Oltob()], HiltonSlots);

        Assert.Equal([Hour(13), Hour(15)], options.Select(o => o.Time));
    }

    [Fact]
    public void Lists_only_presenters_who_fit_the_sector_and_hour()
    {
        var busyAtOne = Oltob(id: 201, new BookedMeeting(999, Restaurants, Hour(13)));
        var wrongSector = Open(202, Window(Finance, 8, 18));
        var morningOnly = Open(203, Window(Restaurants, 8, 12));

        var options = MatchFinder.FindOptions(Cib(), Restaurants, [Oltob(), busyAtOne, wrongSector, morningOnly], HiltonSlots);

        Assert.Equal([200], options.Single(o => o.Time == Hour(13)).PresenterIds);
        Assert.Equal([200, 201], options.Single(o => o.Time == Hour(14)).PresenterIds);
    }

    [Fact]
    public void Returns_nothing_when_no_room_is_free_inside_the_window()
    {
        var morningRooms = new OpenSlot[] { new(1, Hour(9)), new(2, Hour(10)) };

        Assert.Empty(MatchFinder.FindOptions(Cib(), Restaurants, [Oltob()], morningRooms));
    }
}
