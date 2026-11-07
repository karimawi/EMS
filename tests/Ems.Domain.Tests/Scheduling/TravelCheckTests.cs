using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Scheduling;

public sealed class TravelCheckTests
{
    private const int Hilton = 1;
    private const int Marriott = 2;

    [Fact]
    public void Staying_in_the_hotel_someone_is_already_in_is_a_good_fit()
    {
        var finding = TravelCheck.Check([new Whereabouts(Hour(13), Hilton)], Hour(14), Hilton);

        Assert.Equal(new TravelFinding(TravelFit.SameHotel, new Whereabouts(Hour(13), Hilton)), finding);
    }

    [Fact]
    public void Changing_hotels_back_to_back_is_flagged_on_either_side_of_the_hour()
    {
        Assert.Equal(TravelFit.HotelChange, TravelCheck.Check([new Whereabouts(Hour(13), Hilton)], Hour(14), Marriott).Fit);
        Assert.Equal(TravelFit.HotelChange, TravelCheck.Check([new Whereabouts(Hour(15), Hilton)], Hour(14), Marriott).Fit);
    }

    [Fact]
    public void Half_an_hour_is_enough_to_change_hotels()
    {
        Assert.Equal(TravelFit.Unaffected, TravelCheck.Check([new Whereabouts(Hour(12, 30), Hilton)], Hour(14), Marriott).Fit);
        Assert.Equal(TravelFit.HotelChange, TravelCheck.Check([new Whereabouts(Hour(12, 45), Hilton)], Hour(14), Marriott).Fit);
    }

    [Fact]
    public void A_hotel_change_outweighs_staying_put()
    {
        Whereabouts[] day = [new(Hour(13), Hilton), new(Hour(15), Marriott)];

        Assert.Equal(new TravelFinding(TravelFit.HotelChange, new Whereabouts(Hour(15), Marriott)), TravelCheck.Check(day, Hour(14), Hilton));
    }

    [Fact]
    public void Meetings_further_away_do_not_matter()
    {
        Assert.Equal(TravelFinding.Unaffected, TravelCheck.Check([new Whereabouts(Hour(10), Hilton)], Hour(14), Marriott));
    }
}
