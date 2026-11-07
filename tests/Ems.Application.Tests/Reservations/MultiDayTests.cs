using Ems.Application.Common;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Reservations;

/// <summary>An event over two days: the rules hold day by day, and nothing on one day gets in the way of the other.</summary>
public sealed class MultiDayTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);

        // The Hilton's rooms offer the same hours on the second day.
        await _db.SlotsAsync(_brief.Room1Id, NextDay, 13, 14, 15);
        await _db.SlotsAsync(_brief.Room2Id, NextDay, 13, 15);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private IBookingService Booking => _db.Get<IBookingService>();

    [Fact]
    public async Task People_only_meet_on_a_day_they_both_gave_hours_for()
    {
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 16));
        await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 16, NextDay));

        Assert.Empty((await Booking.FindOptionsAsync(beltone, _brief.Finance)).Value);
        var miss = Assert.Single((await Booking.ExplainMissesAsync(beltone, _brief.Finance)).Value);
        Assert.Equal(
            "Their Finance hours (1:00 PM – 4:00 PM on Mon 9 Nov) never overlap Beltone's (1:00 PM – 4:00 PM on Sun 8 Nov) long enough for a meeting.",
            miss.Why);
    }

    [Fact]
    public async Task Offers_the_open_hours_of_every_day_they_share_in_day_order()
    {
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 14, 16, NextDay), Window(_brief.Finance, 13, 15));
        await _db.PresenterAsync("Fawry", Window(_brief.Finance, 9, 17), Window(_brief.Finance, 9, 17, NextDay));

        var options = (await Booking.FindOptionsAsync(beltone, _brief.Finance)).Value;

        Assert.Equal([Hours(13, 14), Hours(14, 15), Hours(14, 15, NextDay), Hours(15, 16, NextDay)], options.Select(option => option.Time));
    }

    [Fact]
    public async Task A_slot_on_a_day_outside_their_hours_cannot_be_booked()
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 13, NextDay);

        var refused = await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));

        Assert.Equal(ErrorKind.Conflict, refused.Error?.Kind);
        Assert.Equal("CIB is not available for Restaurants on Mon 9 Nov, 1:00 PM – 2:00 PM.", refused.Error!.Message);
    }

    [Fact]
    public async Task The_same_hour_on_two_days_are_two_different_meetings_for_the_rooms_and_the_people()
    {
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 14), Window(_brief.Finance, 13, 14, NextDay));
        var fawry = await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 14), Window(_brief.Finance, 13, 14, NextDay));
        var paynile = await _db.PresenterAsync("PayNile", Window(_brief.Finance, 13, 14), Window(_brief.Finance, 13, 14, NextDay));

        var first = await Booking.BookAsync(new BookingRequest(beltone, fawry, _brief.Finance, await _db.SlotIdAsync(_brief.Room1Id, 13)));
        var second = await Booking.BookAsync(new BookingRequest(beltone, paynile, _brief.Finance, await _db.SlotIdAsync(_brief.Room1Id, 13, NextDay)));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess, second.Error?.Message);
        var times = (await _db.Get<IReservationService>().ListAsync(new MeetingQuery { InvestorId = beltone })).Select(meeting => meeting.Time);
        Assert.Equal([Hours(13, 14), Hours(13, 14, NextDay)], times);
        Assert.Single(await _db.Get<IReservationService>().ListAsync(new MeetingQuery { InvestorId = beltone, Day = NextDay }));
    }

    [Fact]
    public async Task The_auto_scheduler_plans_every_day_and_keeps_each_pair_on_a_day_they_share()
    {
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 14, NextDay));
        await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 14, NextDay));

        var plan = await Booking.ProposeScheduleAsync();

        Assert.Contains(plan, meeting => meeting.Request.InvestorId == beltone && meeting.Time == Hours(13, 14, NextDay));
        Assert.Contains(plan, meeting => meeting.Request.InvestorId == _brief.CibId && meeting.Time.Day == Day);
        Assert.DoesNotContain(plan, meeting => meeting.Request.InvestorId == _brief.CibId && meeting.Time.Day == NextDay);
    }

    [Fact]
    public async Task A_hotel_change_is_only_a_rush_on_the_same_day()
    {
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));
        var marriott = await _db.HotelAsync("Marriott");
        var zooba = await _db.PresenterAsync("Zooba", Window(_brief.Restaurants, 13, 16), Window(_brief.Restaurants, 13, 16, NextDay));

        var sameDay = await Booking.CheckTravelAsync(_brief.CibId, zooba, Hours(14, 15));
        var nextDay = await Booking.CheckTravelAsync(_brief.CibId, zooba, Hours(14, 15, NextDay));

        Assert.Equal(TravelFit.HotelChange, sameDay[marriott].Fit);
        Assert.Empty(nextDay);
    }

    [Fact]
    public async Task Someone_can_give_the_same_hours_on_two_days()
    {
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 16), Window(_brief.Finance, 13, 16, NextDay));

        var person = (await _db.Get<IParticipantService<Investor>>().ListAsync()).Single(investor => investor.Id == beltone);

        Assert.Equal([Hours(13, 16), Hours(13, 16, NextDay)], person.Availability.Select(window => window.Time));
    }

    [Fact]
    public async Task Hours_cannot_be_taken_off_a_day_that_still_has_a_meeting()
    {
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));
        var investors = _db.Get<IParticipantService<Investor>>();
        var form = (await investors.GetForEditAsync(_brief.CibId))!;
        foreach (var window in form.Input.Availability)
        {
            window.Day = NextDay;
        }

        var refused = await investors.UpdateAsync(_brief.CibId, form.Input);

        Assert.Equal(ErrorKind.Validation, refused.Error?.Kind);
        Assert.Contains("on Sun 8 Nov, 1:00 PM – 2:00 PM would no longer fit", refused.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_report_procedures_list_the_days_and_filter_by_one()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The rpt procedures only exist on SQL Server.");
        var beltone = await _db.InvestorAsync("Beltone", Window(_brief.Finance, 13, 14, NextDay));
        var fawry = await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 14, NextDay));
        await Booking.BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));
        await Booking.BookAsync(new BookingRequest(beltone, fawry, _brief.Finance, await _db.SlotIdAsync(_brief.Room2Id, 13, NextDay)));
        await using var context = _db.CreateContext();
        var cancellation = TestContext.Current.CancellationToken;

        var days = await context.Database.SqlQueryRaw<DayRow>("EXEC rpt.usp_DayOptions").ToListAsync(cancellation);
        var nextDay = await context.Database
            .SqlQueryRaw<ScheduleRow>("EXEC rpt.usp_MeetingSchedule @MeetingDate = @day", new SqlParameter("@day", NextDay.ToDateTime(TimeOnly.MinValue)))
            .ToListAsync(cancellation);
        var kpis = await context.Database
            .SqlQueryRaw<KpiRow>("EXEC rpt.usp_EventKpis @MeetingDate = @day", new SqlParameter("@day", NextDay.ToDateTime(TimeOnly.MinValue)))
            .ToListAsync(cancellation);

        Assert.Equal([new DayRow(null, "(All days)"), new DayRow(Day, "Sunday 8 November 2026"), new DayRow(NextDay, "Monday 9 November 2026")], days);
        Assert.Equal([new ScheduleRow(NextDay, At(13), "Beltone", "Fawry", "Conference Room 2")], nextDay);
        Assert.Equal(new KpiRow(5.0m, 1.0m, 1), Assert.Single(kpis));
    }

    [Fact]
    public async Task Hours_without_a_day_are_refused()
    {
        var input = Person("Beltone", new AvailabilityInput { SectorId = _brief.Finance, Start = At(13), End = At(16) });

        var refused = await _db.Get<IParticipantService<Investor>>().CreateAsync(input);

        Assert.Equal(ErrorKind.Validation, refused.Error?.Kind);
        Assert.Contains("Choose a day.", refused.Error!.Message, StringComparison.Ordinal);
    }

    private sealed record DayRow(DateOnly? MeetingDate, string DayLabel);

    private sealed record ScheduleRow(DateOnly MeetingDate, TimeOnly StartTime, string InvestorName, string PresenterName, string ConferenceRoomName);

    private sealed record KpiRow(decimal TotalRoomHours, decimal BookedRoomHours, int Meetings);
}
