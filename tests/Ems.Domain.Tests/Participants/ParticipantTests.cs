using Ems.Domain.Common;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Agendas;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Participants;

public sealed class ParticipantTests
{
    [Fact]
    public void Requires_a_name_and_a_mobile()
    {
        Assert.Throws<DomainException>(() => Investor.Create(" ", "01001234567", email: null, website: null));
        Assert.Throws<DomainException>(() => Investor.Create("CIB", " - ", email: null, website: null));
    }

    [Fact]
    public void Updating_contact_details_renews_the_concurrency_stamp()
    {
        var investor = Investor.Create("CIB", "+20 100 123 4567", email: null, website: null);
        var stamp = investor.ConcurrencyStamp;

        investor.UpdateContact("CIB Egypt", "01001234567", "deals@cib.example", website: null);

        Assert.NotEqual(stamp, investor.ConcurrencyStamp);
        Assert.Equal("01001234567", investor.Mobile);
    }

    [Fact]
    public void Availability_supports_several_sectors_and_merges_overlapping_windows()
    {
        var investor = Investor.Create("Investor X", "01001234567", email: null, website: null);

        investor.SetAvailability([Window(Finance, 10, 12), Window(Finance, 11, 13), Window(RealEstate, 16, 20)], []);

        Assert.Equal([Window(Finance, 10, 13), Window(RealEstate, 16, 20)], investor.Windows);
    }

    [Fact]
    public void Availability_needs_at_least_one_window()
    {
        var presenter = Presenter.Create("Oltob", "01001234567", email: null, website: null);

        Assert.Throws<DomainException>(() => presenter.SetAvailability([], []));
    }

    [Fact]
    public void A_window_must_be_long_enough_for_a_meeting()
    {
        var presenter = Presenter.Create("Oltob", "01001234567", email: null, website: null);
        var halfHour = new SectorWindow(Restaurants, new TimeRange(At(9), At(9, 30)));

        Assert.Throws<DomainException>(() => presenter.SetAvailability([halfHour], []));
    }

    [Fact]
    public void Availability_cannot_be_narrowed_under_a_confirmed_meeting()
    {
        var presenter = Presenter.Create("Oltob", "01001234567", email: null, website: null);
        var meeting = new BookedMeeting(CounterpartId: 1, Restaurants, Hour(14));
        presenter.SetAvailability([Window(Restaurants, 8, 16)], [meeting]);

        Assert.Throws<DomainException>(() => presenter.SetAvailability([Window(Restaurants, 8, 14)], [meeting]));
        presenter.SetAvailability([Window(Restaurants, 13, 15)], [meeting]);
        Assert.Equal([Window(Restaurants, 13, 15)], presenter.Windows);
    }
}
