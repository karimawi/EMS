using Ems.Application.Common;
using Ems.Application.Dashboard;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Reservations;

public sealed class MeetingOutcomeTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;
    private int _cibMeetsOltob;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
        _cibMeetsOltob = (await Booking.BookAsync(
            new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)))).Value;
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private IBookingService Booking => _db.Get<IBookingService>();

    private IReservationService Reservations => _db.Get<IReservationService>();

    [Fact]
    public async Task Records_how_a_meeting_went()
    {
        Assert.Equal(MeetingOutcome.Scheduled, (await MeetingAsync()).Outcome);

        Assert.True((await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.CheckedIn)).IsSuccess);
        Assert.Equal(MeetingOutcome.CheckedIn, (await MeetingAsync()).Outcome);

        Assert.True((await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.DealInterest)).IsSuccess);
        Assert.Equal(MeetingOutcome.DealInterest, (await MeetingAsync()).Outcome);
        await using var context = _db.CreateContext();
        Assert.NotNull((await context.Reservations.SingleAsync()).OutcomeRecordedAtUtc);
    }

    [Fact]
    public async Task A_meeting_that_took_place_cannot_be_cancelled_until_it_is_set_back()
    {
        await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.CheckedIn);

        var cancelled = await Reservations.CancelAsync(_cibMeetsOltob, "Changed our minds");

        Assert.Equal(ErrorKind.Validation, cancelled.Error?.Kind);
        Assert.Contains("already taken place", cancelled.Error!.Message, StringComparison.Ordinal);

        await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.Scheduled);
        Assert.True((await Reservations.CancelAsync(_cibMeetsOltob, "Changed our minds")).IsSuccess);
    }

    [Fact]
    public async Task A_cancelled_or_unknown_meeting_has_no_outcome_to_record()
    {
        await Reservations.CancelAsync(_cibMeetsOltob, null);

        Assert.Equal(ErrorKind.Validation, (await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.NoMatch)).Error?.Kind);
        Assert.Equal(ErrorKind.NotFound, (await Reservations.RecordOutcomeAsync(_cibMeetsOltob + 100, MeetingOutcome.NoMatch)).Error?.Kind);
    }

    [Fact]
    public async Task The_dashboard_counts_room_hours_and_ranks_sectors_by_interest()
    {
        var financeMeeting = await BookFinanceMeetingAtTwoAsync();
        await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.DealInterest);
        await Reservations.RecordOutcomeAsync(financeMeeting, MeetingOutcome.NoMatch);

        var snapshot = await _db.Get<IDashboardService>().GetAsync();

        Assert.Equal((5.0, 2.0, 0.4), (snapshot.RoomHours, snapshot.BookedRoomHours, snapshot.RoomUtilization));
        Assert.Equal(new OutcomeTally(Meetings: 2, Held: 2, DealInterest: 1, FollowUps: 0, NoMatch: 1), snapshot.Outcomes);
        Assert.Equal(0.5, snapshot.Outcomes.InterestRate);
        Assert.Equal(["Restaurants", "Finance"], snapshot.SectorInterest.Select(sector => sector.Name));
        Assert.Equal(1, snapshot.SectorInterest[0].Tally.DealInterest);
    }

    [Fact]
    public async Task The_report_procedures_agree_with_the_dashboard()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The rpt procedures only exist on SQL Server.");
        var financeMeeting = await BookFinanceMeetingAtTwoAsync();
        await Reservations.RecordOutcomeAsync(_cibMeetsOltob, MeetingOutcome.FollowUp);
        await Reservations.RecordOutcomeAsync(financeMeeting, MeetingOutcome.CheckedIn);
        await using var context = _db.CreateContext();

        var kpis = Assert.Single(await context.Database.SqlQueryRaw<KpiRow>("EXEC rpt.usp_EventKpis").ToListAsync(TestContext.Current.CancellationToken));
        var sectors = await context.Database.SqlQueryRaw<SectorRow>("EXEC rpt.usp_SectorInterest").ToListAsync(TestContext.Current.CancellationToken);
        var schedule = await context.Database.SqlQueryRaw<ScheduleRow>("EXEC rpt.usp_MeetingSchedule").ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new KpiRow(5.0m, 2.0m, 0.4m, 2, 2, 0, 1, 0), kpis);
        Assert.Equal(
            [new SectorRow("Restaurants", 1, 1, 0, 1, 0, 1.0m), new SectorRow("Finance", 1, 1, 0, 0, 0, null)],
            sectors);
        Assert.Equal(["Follow-up requested", "Checked in"], schedule.OrderBy(row => row.StartTime).Select(row => row.OutcomeLabel));
    }

    private async Task<MeetingSummary> MeetingAsync() =>
        Assert.Single(await Reservations.ListAsync(new MeetingQuery { ReservationId = _cibMeetsOltob }));

    private async Task<int> BookFinanceMeetingAtTwoAsync()
    {
        var fawry = await _db.PresenterAsync("Fawry", Window(_brief.Finance, 13, 16));
        return (await Booking.BookAsync(new BookingRequest(_brief.CibId, fawry, _brief.Finance, await _db.SlotIdAsync(_brief.Room1Id, 14)))).Value;
    }

    private sealed record KpiRow(
        decimal TotalRoomHours, decimal BookedRoomHours, decimal RoomUtilization, int Meetings, int Held, int DealInterest, int FollowUps, int NoMatch);

    private sealed record SectorRow(string SectorName, int Meetings, int Held, int DealInterest, int FollowUps, int NoMatch, decimal? InterestRate);

    private sealed record ScheduleRow(TimeOnly StartTime, string OutcomeLabel);
}
