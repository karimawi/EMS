using Ems.Domain.Common;
using Ems.Domain.Hotels;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Hotels;

public sealed class HotelTests
{
    [Fact]
    public void Normalizes_text_and_phone_numbers()
    {
        var hotel = new Hotel("  Hilton   Cairo ", "Cairo", phone: "+20 (2) 2578-0444");

        Assert.Equal("Hilton Cairo", hotel.Name);
        Assert.Equal("+20225780444", hotel.Phone);
        Assert.Null(hotel.Email);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rejects_star_ratings_outside_one_to_five(int stars)
    {
        Assert.Throws<DomainException>(() => new Hotel("Hilton", "Cairo", starRating: stars));
    }

    [Fact]
    public void Room_names_are_unique_within_a_hotel_regardless_of_case()
    {
        var hotel = new Hotel("Hilton", "Cairo");
        hotel.AddRoom("Conference Room 1", 20);

        Assert.Throws<DomainException>(() => hotel.AddRoom("conference room 1", 10));
    }

    [Fact]
    public void A_room_offers_one_hour_slots()
    {
        var room = new Hotel("Hilton", "Cairo").AddRoom("Conference Room 1", 20);

        var slot = room.AddSlot(default, At(13));

        Assert.Equal(Hour(13), slot.Time);
    }

    [Fact]
    public void A_room_accepts_back_to_back_slots_but_not_overlapping_ones()
    {
        var room = new Hotel("Hilton", "Cairo").AddRoom("Conference Room 1", 20);
        room.AddSlot(default, At(13));

        room.AddSlot(default, At(14));

        Assert.Throws<DomainException>(() => room.AddSlot(default, At(13, 30)));
        Assert.False(room.CanHost(Hour(14, 15)));
        Assert.True(room.CanHost(Hour(15)));
    }

    [Fact]
    public void The_same_hour_on_another_day_is_a_different_slot()
    {
        var room = new Hotel("Hilton", "Cairo").AddRoom("Conference Room 1", 20);
        var saturday = new DateOnly(2026, 11, 7);
        room.AddSlot(saturday, At(13));

        var sunday = room.AddSlot(saturday.AddDays(1), At(13));

        Assert.Equal(Hour(13).On(saturday.AddDays(1)), sunday.Time);
        Assert.Throws<DomainException>(() => room.AddSlot(saturday, At(13, 30)));
    }

    [Fact]
    public void Slots_cannot_cross_midnight()
    {
        var room = new Hotel("Hilton", "Cairo").AddRoom("Ballroom", 200);

        Assert.Throws<DomainException>(() => room.AddSlot(default, At(23, 30)));
    }
}
