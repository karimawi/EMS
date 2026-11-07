using Ems.Application.Common;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Reservations;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Reservations;

/// <summary>Moving a booked meeting to another day, time or room, with the same people and sector.</summary>
public sealed class MoveMeetingTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;
    private int _beltone;
    private int _fawry;
    private int _meeting;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
        await _db.SlotsAsync(_brief.Room1Id, NextDay, 10, 11);

        _beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 16), Window(_brief.Finance, 10, 12, NextDay));
        _fawry = await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 16), Window(_brief.Finance, 11, 12, NextDay));
        _meeting = (await Booking.BookAsync(new BookingRequest(_beltone, _fawry, _brief.Finance, await _db.SlotIdAsync(_brief.Room1Id, 14), "Bring the deck"))).Value;
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private IBookingService Booking => _db.Get<IBookingService>();

    private IReservationService Reservations => _db.Get<IReservationService>();

    [Fact]
    public async Task Offers_every_time_both_could_meet_on_any_day_including_where_it_is_now()
    {
        var options = (await Booking.FindMoveOptionsAsync(_meeting)).Value;

        Assert.Equal([Hours(13, 14), Hours(14, 15), Hours(15, 16), Hours(11, 12, NextDay)], options.Select(option => option.Time));
        var current = Assert.Single(options, option => option.IsCurrent);
        Assert.Equal(Hours(14, 15), current.Time);
        Assert.Equal(["Conference Room 1", "Conference Room 2"], options[0].Hotels.Single().Rooms.Select(room => room.Name));
    }

    [Fact]
    public async Task Moves_the_meeting_to_another_day_and_frees_the_old_slot()
    {
        var oldSlot = await _db.SlotIdAsync(_brief.Room1Id, 14);

        var moved = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 11, NextDay), "Moved at their request");

        Assert.True(moved.IsSuccess, moved.Error?.Message);
        var meeting = Assert.Single(await Reservations.ListAsync(new MeetingQuery { ReservationId = _meeting }));
        Assert.Equal((Hours(11, 12, NextDay), "Moved at their request"), (meeting.Time, meeting.Notes));
        var cibAtTwo = await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, oldSlot));
        Assert.True(cibAtTwo.IsSuccess, cibAtTwo.Error?.Message);
    }

    [Fact]
    public async Task Changing_only_the_notes_keeps_the_rest()
    {
        var sameSlot = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 14), "New notes");
        Assert.True(sameSlot.IsSuccess);

        var meeting = Assert.Single(await Reservations.ListAsync(new MeetingQuery { ReservationId = _meeting }));
        Assert.Equal((Hours(14, 15), "Conference Room 1", "New notes"), (meeting.Time, meeting.RoomName, meeting.Notes));
    }

    [Fact]
    public async Task Refuses_a_taken_slot_and_hours_either_of_them_did_not_give()
    {
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));

        var taken = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 13), null);
        var presenterAway = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 10, NextDay), null);

        Assert.Equal("Conference Room 1 is already booked on Sun 8 Nov, 1:00 PM – 2:00 PM.", taken.Error?.Message);
        Assert.Equal("Fawry is not available for Finance on Mon 9 Nov, 10:00 AM – 11:00 AM.", presenterAway.Error?.Message);
        Assert.Equal(Hours(14, 15), Assert.Single(await Reservations.ListAsync(new MeetingQuery { ReservationId = _meeting })).Time);
    }

    [Fact]
    public async Task A_meeting_that_took_place_or_was_cancelled_stays_where_it_was()
    {
        await Reservations.RecordOutcomeAsync(_meeting, MeetingOutcome.CheckedIn);
        var held = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 15), null);
        Assert.Equal(ErrorKind.Validation, held.Error?.Kind);
        Assert.Contains("already taken place", held.Error!.Message, StringComparison.Ordinal);
        Assert.Equal(ErrorKind.Validation, (await Booking.FindMoveOptionsAsync(_meeting)).Error?.Kind);

        await Reservations.RecordOutcomeAsync(_meeting, MeetingOutcome.Scheduled);
        await Reservations.CancelAsync(_meeting, null);
        var cancelled = await Booking.MoveAsync(_meeting, await _db.SlotIdAsync(_brief.Room1Id, 15), null);
        Assert.Contains("was cancelled", cancelled.Error?.Message, StringComparison.Ordinal);
        Assert.Equal(ErrorKind.NotFound, (await Booking.MoveAsync(_meeting + 100, 1, null)).Error?.Kind);
    }
}
