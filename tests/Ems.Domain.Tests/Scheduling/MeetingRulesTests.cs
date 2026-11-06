using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Agendas;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Scheduling;

/// <summary>The example from the brief, where Oltob (Restaurants, 8 AM to 4 PM) meets CIB (Restaurants among others, 1 to 4 PM).</summary>
public sealed class MeetingRulesTests
{
    [Theory]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    public void They_can_meet_in_any_hour_both_are_open_to(int hour)
    {
        Assert.Null(MeetingRules.FindConflict(Cib(), Oltob(), Restaurants, Hour(hour)));
    }

    [Fact]
    public void They_cannot_meet_before_the_investor_is_free()
    {
        Assert.Equal(MeetingConflict.InvestorUnavailable, MeetingRules.FindConflict(Cib(), Oltob(), Restaurants, Hour(11)));
    }

    [Fact]
    public void The_whole_hour_must_fit_inside_both_windows()
    {
        Assert.Equal(MeetingConflict.InvestorUnavailable, MeetingRules.FindConflict(Cib(), Oltob(), Restaurants, Hour(15, 30)));
    }

    [Fact]
    public void They_must_share_the_sector()
    {
        Assert.Equal(MeetingConflict.PresenterUnavailable, MeetingRules.FindConflict(Cib(), Oltob(), Finance, Hour(13)));
    }

    [Fact]
    public void An_overlapping_meeting_makes_the_investor_busy()
    {
        var investor = Cib(meetings: new BookedMeeting(201, IT, Hour(13, 30)));

        Assert.Equal(MeetingConflict.InvestorBusy, MeetingRules.FindConflict(investor, Oltob(), Restaurants, Hour(13)));
        Assert.Null(MeetingRules.FindConflict(investor, Oltob(), Restaurants, Hour(14, 30)));
    }

    [Fact]
    public void An_overlapping_meeting_makes_the_presenter_busy()
    {
        var presenter = Oltob(meetings: new BookedMeeting(101, Restaurants, Hour(13)));

        Assert.Equal(MeetingConflict.PresenterBusy, MeetingRules.FindConflict(Cib(), presenter, Restaurants, Hour(13)));
    }

    [Fact]
    public void A_presenter_pitches_to_the_same_investor_only_once()
    {
        var investor = Cib(meetings: new BookedMeeting(200, Restaurants, Hour(13)));
        var presenter = Oltob(meetings: new BookedMeeting(100, Restaurants, Hour(13)));

        Assert.Equal(MeetingConflict.AlreadyMeeting, MeetingRules.FindConflict(investor, presenter, Restaurants, Hour(15)));
    }

    [Fact]
    public void FindCommonSector_picks_a_sector_both_are_open_to_at_that_time()
    {
        var presenter = Open(200, Window(RealEstate, 13, 15), Window(IT, 14, 16));

        Assert.Equal(RealEstate, MeetingRules.FindCommonSector(Cib(), presenter, Hour(13)));
        Assert.Equal(IT, MeetingRules.FindCommonSector(Cib(), presenter, Hour(15)));
        Assert.Null(MeetingRules.FindCommonSector(Cib(), Oltob(), Hour(10)));
    }
}
