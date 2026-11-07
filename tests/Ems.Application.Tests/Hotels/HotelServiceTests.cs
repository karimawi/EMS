using Ems.Application.Common;
using Ems.Application.Hotels;
using Ems.Application.Scheduling;
using Ems.Application.Organizations;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Hotels;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Hotels;

public sealed class HotelServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    private IHotelService Hotels => _db.Get<IHotelService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Describes_the_brief_hotel_room_by_room()
    {
        var hilton = (await Hotels.GetAsync(_brief.HiltonId))!;

        Assert.Equal(["Conference Room 1", "Conference Room 2"], hilton.Rooms.Select(room => room.Name));
        Assert.Equal(["1:00 PM – 2:00 PM", "2:00 PM – 3:00 PM", "3:00 PM – 4:00 PM"], hilton.Rooms[0].Slots.Select(slot => slot.Time.ToString()));
        Assert.Equal(["1:00 PM – 2:00 PM", "3:00 PM – 4:00 PM"], hilton.Rooms[1].Slots.Select(slot => slot.Time.ToString()));
    }

    [Fact]
    public async Task Shows_who_occupies_a_booked_slot()
    {
        await BookAt(13);

        var slot = (await Hotels.GetAsync(_brief.HiltonId))!.Rooms[0].Slots[0];
        var summary = (await Hotels.ListAsync()).Single();

        Assert.Equal(("CIB", "Oltob", "Restaurants"), (slot.Booking?.InvestorName, slot.Booking?.PresenterName, slot.Booking?.SectorName));
        Assert.Equal((2, 5, 1), (summary.RoomCount, summary.SlotCount, summary.BookedSlotCount));
    }

    [Fact]
    public async Task Hotel_names_are_unique_regardless_of_case_and_spacing()
    {
        var duplicate = await Hotels.CreateAsync(new HotelInput { Name = "  HILTON ", City = "Giza" });

        Assert.Equal(ErrorKind.Conflict, duplicate.Error?.Kind);
    }

    [Fact]
    public async Task The_database_itself_treats_names_differing_only_in_case_as_duplicates()
    {
        // Go around the services. The unique index and its collation have to say no on their own.
        await using var context = _db.CreateContext();
        context.Hotels.Add(new Hotel("hilton", "Giza"));

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_hotel_phone_can_be_a_landline_and_is_kept_with_its_country_code()
    {
        var id = (await Hotels.CreateAsync(new HotelInput { Name = "Four Seasons Nile Plaza", City = "Cairo", Phone = "02 2555 0101" })).Value;
        var wrong = await Hotels.CreateAsync(new HotelInput { Name = "Kempinski", City = "Cairo", Phone = "0100 555" });

        Assert.Equal("+20225550101", (await Hotels.GetAsync(id))!.Phone);
        Assert.Equal(ErrorKind.Validation, wrong.Error?.Kind);
        Assert.Contains("That isn't a valid number in Egypt.", wrong.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_hotel_website_brings_its_icon_and_deleting_the_hotel_deletes_it()
    {
        _db.Icons.Offer("https://fourseasons.com/", Images.Png(3));
        var id = (await Hotels.CreateAsync(new HotelInput { Name = "Four Seasons Nile Plaza", City = "Cairo", Website = "FourSeasons.com" })).Value;

        var hotel = (await Hotels.GetAsync(id))!;
        Assert.Equal("https://fourseasons.com/", hotel.Website);
        Assert.Equal("https://fourseasons.com/apple-touch-icon.png", hotel.Icons.DetectedIconSource);
        Assert.Equal(hotel.IconId, (await Hotels.ListAsync()).Single(summary => summary.Id == id).IconId);

        Assert.True((await Hotels.DeleteAsync(id)).IsSuccess);
        await using var db = _db.CreateContext();
        Assert.Empty(await db.CompanyIcons.ToListAsync());
    }

    [Fact]
    public async Task An_uploaded_hotel_icon_wins_over_the_one_from_its_website()
    {
        _db.Icons.Offer("https://fourseasons.com/", Images.Png(3));
        var input = new HotelInput { Name = "Four Seasons Nile Plaza", City = "Cairo", Website = "fourseasons.com" };
        input.UploadedIcon = _db.Get<ICompanyIconService>().CheckUpload(Images.RealGif()).Value;

        var hotel = (await Hotels.GetAsync((await Hotels.CreateAsync(input)).Value))!;

        Assert.Equal(hotel.Icons.CustomIconId, hotel.IconId);
        Assert.NotNull(hotel.Icons.DetectedIconId);
    }

    [Fact]
    public async Task Room_names_are_unique_within_a_hotel()
    {
        var duplicate = await Hotels.AddRoomAsync(_brief.HiltonId, new RoomInput { Name = "conference room 1", Capacity = 8 });

        Assert.Equal(ErrorKind.Validation, duplicate.Error?.Kind);
    }

    [Fact]
    public async Task Adding_a_range_of_slots_skips_the_ones_that_overlap()
    {
        var added = await Hotels.AddSlotsAsync(_brief.Room2Id, [Day], [At(12), At(13), At(13, 30), At(14), At(16)]);

        Assert.Equal(3, added.Value.Added);
        Assert.Equal(["1:00 PM – 2:00 PM", "1:30 PM – 2:30 PM"], added.Value.Skipped.Select(time => time.ToString()));
    }

    [Fact]
    public async Task The_same_hours_can_go_on_several_days_and_only_clash_on_the_same_day()
    {
        var added = await Hotels.AddSlotsAsync(_brief.Room2Id, [NextDay, Day], [At(13), At(14)]);

        Assert.Equal(3, added.Value.Added);
        Assert.Equal([Hours(13, 14)], added.Value.Skipped);
        var room = (await Hotels.GetAsync(_brief.HiltonId))!.Rooms.Single(room => room.Id == _brief.Room2Id);
        Assert.Equal(
            [Hours(13, 14), Hours(14, 15), Hours(15, 16), Hours(13, 14, NextDay), Hours(14, 15, NextDay)],
            room.Slots.Select(slot => slot.Time));
    }

    [Fact]
    public async Task The_event_days_are_the_days_with_room_slots()
    {
        var days = _db.Get<IEventDayService>();
        Assert.Equal([Day], await days.ListAsync());

        await _db.SlotsAsync(_brief.Room1Id, NextDay.AddDays(1), 9);

        Assert.Equal([Day, NextDay.AddDays(1)], await days.ListAsync());
    }

    [Fact]
    public async Task A_slot_with_a_confirmed_meeting_cannot_be_deleted()
    {
        var reservation = await BookAt(13);
        var slotId = await _db.SlotIdAsync(_brief.Room1Id, 13);

        var refused = await Hotels.DeleteSlotAsync(slotId);
        await _db.Get<IReservationService>().CancelAsync(reservation, null);
        var deleted = await Hotels.DeleteSlotAsync(slotId);

        Assert.Equal(ErrorKind.Conflict, refused.Error?.Kind);
        Assert.True(deleted.IsSuccess);
    }

    [Fact]
    public async Task Deleting_a_hotel_removes_its_rooms_slots_and_cancelled_history()
    {
        var reservation = await BookAt(14);
        Assert.Equal(ErrorKind.Conflict, (await Hotels.DeleteAsync(_brief.HiltonId)).Error?.Kind);
        await _db.Get<IReservationService>().CancelAsync(reservation, "Venue changed");

        var deleted = await Hotels.DeleteAsync(_brief.HiltonId);

        Assert.True(deleted.IsSuccess);
        Assert.Empty(await Hotels.ListAsync());
        Assert.Empty(await _db.Get<IReservationService>().ListAsync(new MeetingQuery { Status = null }));
    }

    private async Task<int> BookAt(int hour)
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, hour);
        return (await _db.Get<IBookingService>().BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot))).Value;
    }
}
