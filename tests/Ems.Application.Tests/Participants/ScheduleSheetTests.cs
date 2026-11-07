using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Participants;

public sealed class ScheduleSheetTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Shows_each_side_of_a_meeting_the_person_it_is_with()
    {
        await _db.Get<IBookingService>().BookAsync(
            new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));
        var sheets = _db.Get<IScheduleSheetService>();

        var investor = await sheets.InvestorAsync(_brief.CibId);
        var presenter = await sheets.PresenterAsync(_brief.OltobId);

        Assert.NotNull(investor);
        Assert.True(investor.IsInvestor);
        Assert.Equal("CIB", investor.Person.Name);
        var meeting = Assert.Single(investor.Meetings);
        Assert.Equal("Oltob", meeting.With);
        Assert.Equal("Hilton", meeting.Meeting.HotelName);
        Assert.Equal(SheetGap.None, meeting.Before);
        Assert.Equal(["Finance", "IT", "Real Estate", "Restaurants"], investor.Sectors.Select(sector => sector.Name));
        Assert.All(investor.Sectors, sector => Assert.Equal([Hours(13, 16)], sector.Hours));
        Assert.Equal([Day], investor.Dates);

        Assert.NotNull(presenter);
        Assert.False(presenter.IsInvestor);
        Assert.Equal("CIB", Assert.Single(presenter.Meetings).With);
    }

    [Fact]
    public async Task Has_no_sheet_for_someone_who_is_not_registered()
    {
        Assert.Null(await _db.Get<IScheduleSheetService>().InvestorAsync(_brief.OltobId + 100));
    }

    [Fact]
    public void Notes_free_time_and_hotel_changes_between_meetings()
    {
        var person = new ParticipantSummary(1, "CIB", "+20 100 000 0000", null, null, null, [], 5);
        var meetings = new[]
        {
            Meeting(15, 4, "Four Seasons"),
            Meeting(9, 1, "Hilton"),
            Meeting(10, 1, "Hilton"),
            Meeting(12, 1, "Hilton"),
            Meeting(13, 2, "Marriott"),
            Meeting(14, 2, "Marriott", ReservationStatus.Cancelled),
        };

        var sheet = ScheduleSheet.Build(person, isInvestor: true, meetings, new Dictionary<int, Guid?>(), new Dictionary<int, SectorIcon>());

        Assert.Equal([9, 10, 12, 13, 15], sheet.Meetings.Select(entry => entry.Meeting.Time.Start.Hour));
        Assert.Equal(
            [
                SheetGap.None, // the first of the day
                SheetGap.None, // straight on, same hotel
                new SheetGap(SheetGapKind.Break, TimeSpan.FromHours(1), null),
                new SheetGap(SheetGapKind.Rush, TimeSpan.Zero, "Marriott"),
                new SheetGap(SheetGapKind.Move, TimeSpan.FromHours(1), "Four Seasons"), // the cancelled 2 PM doesn't count
            ],
            sheet.Meetings.Select(entry => entry.Before));
        Assert.Equal(3, sheet.HotelCount);
    }

    [Fact]
    public void Lays_out_each_day_on_its_own_and_starts_every_day_without_a_gap()
    {
        var person = new ParticipantSummary(1, "CIB", "+20 100 000 0000", null, null, null, [], 3);
        var meetings = new[]
        {
            Meeting(10, 2, "Marriott", day: NextDay),
            Meeting(15, 1, "Hilton"),
            Meeting(9, 1, "Hilton", day: NextDay),
        };

        var sheet = ScheduleSheet.Build(person, isInvestor: true, meetings, new Dictionary<int, Guid?>(), new Dictionary<int, SectorIcon>());

        Assert.Equal([Day, NextDay], sheet.Dates);
        Assert.Equal([[15], [9, 10]], sheet.Days.Select(day => day.Meetings.Select(entry => entry.Meeting.Time.Start.Hour)));
        Assert.Equal(SheetGap.None, sheet.Days[1].Meetings[0].Before); // Hilton at 3 PM the day before is no reason to hurry.
        Assert.Equal(SheetGapKind.Rush, sheet.Days[1].Meetings[1].Before.Kind);
        Assert.Equal(3, sheet.MeetingCount);
        Assert.Equal((At(9), At(11)), (sheet.Days[1].Starts, sheet.Days[1].Ends));
    }

    private static MeetingSummary Meeting(int hour, int hotelId, string hotelName, ReservationStatus status = ReservationStatus.Confirmed, DateOnly? day = null) =>
        new(
            hour + (day == NextDay ? 100 : 0),
            Hours(hour, hour + 1, day),
            hotelId,
            hotelName,
            hotelId * 10,
            "Salon",
            1,
            "Finance",
            1,
            "CIB",
            "+20 100 000 0000",
            100 + hour,
            $"Presenter {hour}",
            "+20 100 000 0001",
            status,
            null,
            DateTime.UnixEpoch,
            null,
            null);
}
