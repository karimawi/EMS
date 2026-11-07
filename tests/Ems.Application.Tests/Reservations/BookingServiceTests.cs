using Ems.Application.Common;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Reservations;

public sealed class BookingServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    private IBookingService Booking => _db.Get<IBookingService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Offers_the_hours_from_the_brief_with_only_the_free_rooms()
    {
        var options = (await Booking.FindOptionsAsync(_brief.CibId, _brief.Restaurants)).Value;

        Assert.Equal(["1:00 PM – 2:00 PM", "2:00 PM – 3:00 PM", "3:00 PM – 4:00 PM"], options.Select(option => option.Time.ToString()));
        Assert.All(options, option => Assert.Equal("Oltob", Assert.Single(option.Presenters).Name));
        Assert.Equal([2, 1, 2], options.Select(option => option.RoomCount));
        Assert.Equal(["Conference Room 1", "Conference Room 2"], options[0].Hotels.Single().Rooms.Select(room => room.Name));
    }

    [Fact]
    public async Task Offers_nothing_for_a_sector_the_presenter_does_not_cover()
    {
        var options = (await Booking.FindOptionsAsync(_brief.CibId, _brief.Finance)).Value;

        Assert.Empty(options);
    }

    [Fact]
    public async Task Explains_why_the_other_presenters_in_the_sector_cannot_meet()
    {
        await _db.PresenterAsync("Koshary Kitchen", Window(_brief.Restaurants, 8, 12));
        await _db.PresenterAsync("Nile Bites", Window(_brief.Restaurants, 13, 14));
        await _db.PresenterAsync("Sakara Cafe", new AvailabilityInput { SectorId = _brief.Restaurants, Day = Day, Start = At(13, 30), End = At(14, 45) });
        await _db.PresenterAsync("Zooba", Window(_brief.Restaurants, 14, 16));
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));

        var misses = (await Booking.ExplainMissesAsync(_brief.CibId, _brief.Restaurants)).Value;

        // Zooba can still meet CIB at 2 PM, so it's offered rather than explained.
        Assert.Equal(
            [
                "Koshary Kitchen: Their Restaurants hours (8:00 AM – 12:00 PM on Sun 8 Nov) never overlap CIB's (1:00 PM – 4:00 PM on Sun 8 Nov) long enough for a meeting.",
                "Nile Bites: Both are available 1:00 PM – 2:00 PM on Sun 8 Nov, but CIB is already booked at 1:00 PM on Sun 8 Nov.",
                "Oltob: Already meeting CIB at 1:00 PM on Sun 8 Nov. A company pitches to each investor only once.",
                "Sakara Cafe: Both are available 1:30 PM – 2:45 PM on Sun 8 Nov, but no room has a slot open then.",
            ],
            misses.Select(miss => $"{miss.Name}: {miss.Why}"));
    }

    [Fact]
    public async Task Recommends_the_hotel_people_are_already_in_and_warns_about_back_to_back_hotel_changes()
    {
        var marriott = await _db.HotelAsync("Marriott Zamalek");
        await _db.RoomAsync(marriott, "Salon A", 14);
        var zooba = await _db.PresenterAsync("Zooba", Window(_brief.Restaurants, 13, 16));
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));

        var notes = await Booking.CheckTravelAsync(_brief.CibId, zooba, Hours(14, 15));

        Assert.Equal(new TravelNote(TravelFit.SameHotel, "CIB is already here from 1:00 PM to 2:00 PM."), notes[_brief.HiltonId]);
        Assert.Equal(new TravelNote(TravelFit.HotelChange, "CIB is at Hilton until 2:00 PM, with no time in between."), notes[marriott]);
    }

    [Fact]
    public async Task Booking_occupies_the_room_the_investor_and_the_presenter_for_that_hour()
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 13);

        var booked = await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));

        Assert.True(booked.IsSuccess);
        var options = (await Booking.FindOptionsAsync(_brief.CibId, _brief.Restaurants)).Value;
        Assert.Empty(options); // CIB and Oltob already met, and a company only pitches to an investor once

        await using var context = _db.CreateContext();
        var reservation = await context.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
    }

    [Fact]
    public async Task A_booked_slot_cannot_be_booked_again()
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 13);
        var nile = await _db.InvestorAsync("Nile Capital", Window(_brief.Restaurants, 9, 17));
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));
        var otherPresenter = await _db.PresenterAsync("Koshk", Window(_brief.Restaurants, 9, 17));

        var second = await Booking.BookAsync(new BookingRequest(nile, otherPresenter, _brief.Restaurants, slot));

        Assert.Equal(ErrorKind.Conflict, second.Error?.Kind);
        Assert.Contains("already booked", second.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_investor_cannot_be_in_two_rooms_at_once()
    {
        var otherPresenter = await _db.PresenterAsync("Koshk", Window(_brief.Restaurants, 9, 17));
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));

        var clash = await Booking.BookAsync(
            new BookingRequest(_brief.CibId, otherPresenter, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room2Id, 13)));

        Assert.Equal("CIB already has a meeting that overlaps Sun 8 Nov, 1:00 PM – 2:00 PM.", clash.Error?.Message);
    }

    [Fact]
    public async Task Booking_outside_the_shared_availability_is_refused()
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 14);

        var outcome = await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Finance, slot));

        Assert.Equal("Oltob is not available for Finance on Sun 8 Nov, 2:00 PM – 3:00 PM.", outcome.Error?.Message);
    }

    [Fact]
    public async Task A_batch_checks_each_request_against_the_ones_before_it()
    {
        var slot13 = await _db.SlotIdAsync(_brief.Room1Id, 13);
        var slot14 = await _db.SlotIdAsync(_brief.Room1Id, 14);

        var outcome = await Booking.BookManyAsync(
        [
            new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot13),
            new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot14),
        ]);

        Assert.Single(outcome.ReservationIds);
        Assert.Equal("CIB and Oltob already have a meeting together.", Assert.Single(outcome.Failures).Reason);
    }

    [Fact]
    public async Task The_database_rejects_a_second_confirmed_reservation_for_a_slot()
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 13);
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));

        // Skip the application rules completely. The filtered unique index still has to refuse.
        await using var context = _db.CreateContext();
        var investor = await context.Investors.SingleAsync(investor => investor.Id == _brief.CibId);
        var presenter = await context.Presenters.SingleAsync(presenter => presenter.Id == _brief.OltobId);
        var roomSlot = await context.RoomSlots.SingleAsync(candidate => candidate.Id == slot);
        context.Reservations.Add(Reservation.Confirm(investor, presenter, roomSlot, _brief.Restaurants, null, DateTime.UtcNow));

        await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task A_racing_booking_for_the_same_person_loses_on_the_concurrency_stamp()
    {
        var koshk = await _db.PresenterAsync("Koshk", Window(_brief.Restaurants, 9, 17));
        var slot13 = await _db.SlotIdAsync(_brief.Room1Id, 13);
        var slot13Room2 = await _db.SlotIdAsync(_brief.Room2Id, 13);

        // Session A loads CIB and decides to book them...
        await using var sessionA = _db.CreateContext();
        var investorA = await sessionA.Investors.SingleAsync(investor => investor.Id == _brief.CibId);
        var presenterA = await sessionA.Presenters.SingleAsync(presenter => presenter.Id == koshk);
        var slotA = await sessionA.RoomSlots.SingleAsync(slot => slot.Id == slot13Room2);

        // ...but session B books CIB for the same hour and saves first.
        Assert.True((await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot13))).IsSuccess);

        sessionA.Reservations.Add(Reservation.Confirm(investorA, presenterA, slotA, _brief.Restaurants, null, DateTime.UtcNow));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => sessionA.SaveChangesAsync());
    }

    [Fact]
    public async Task The_auto_scheduler_proposes_bookable_meetings_and_they_book_cleanly()
    {
        await _db.InvestorAsync("Nile Capital", Window(_brief.Restaurants, 13, 16));
        await _db.PresenterAsync("Koshk", Window(_brief.Restaurants, 13, 16));

        var proposal = await Booking.ProposeScheduleAsync();
        var outcome = await Booking.BookManyAsync([.. proposal.Select(meeting => meeting.Request)]);

        Assert.Equal(4, proposal.Count); // two investors times two presenters, each pair once, and there are five slots
        Assert.Empty(outcome.Failures);
        Assert.Empty(await Booking.ProposeScheduleAsync());
    }
}
