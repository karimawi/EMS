using Ems.Application.Dashboard;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;

namespace Ems.Application.Tests.Dashboard;

public sealed class DashboardServiceTests : IAsyncLifetime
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
    public async Task Summarizes_capacity_demand_and_what_is_left_to_schedule()
    {
        await _db.PresenterAsync("Bayt Realty", Arrange.Window(_brief.Sectors["Real Estate"], 13, 17));
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 13);
        await _db.Get<IBookingService>().BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));

        var snapshot = await _db.Get<IDashboardService>().GetAsync();

        Assert.Equal((2, 5, 1), (snapshot.RoomCount, snapshot.SlotCount, snapshot.BookedSlotCount));
        Assert.Equal(0.2, snapshot.Occupancy);
        Assert.Equal(["Bayt Realty"], snapshot.PresentersWithoutMeetings.Select(presenter => presenter.Name));
        Assert.Empty(snapshot.InvestorsWithoutMeetings);
        Assert.Equal(1, snapshot.SchedulableMeetings); // CIB could still meet Bayt Realty about real estate
        Assert.Equal(["Finance", "IT", "Real Estate", "Restaurants"], snapshot.Sectors.Select(sector => sector.Name));
    }
}
