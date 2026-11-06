using Ems.Application.Common;
using Ems.Application.Sectors;
using Ems.Application.Tests.Support;
using Ems.Domain.Sectors;

namespace Ems.Application.Tests.Sectors;

public sealed class SectorServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    private ISectorService Sectors => _db.Get<ISectorService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Counts_interest_on_both_sides_of_the_market()
    {
        var usage = await Sectors.ListUsageAsync();

        Assert.Equal(new SectorUsage(_brief.Restaurants, "Restaurants", SectorIcon.Restaurants, 1, 1, 0), usage.Single(sector => sector.Name == "Restaurants"));
        Assert.Equal(new SectorUsage(_brief.Finance, "Finance", SectorIcon.Finance, 1, 0, 0), usage.Single(sector => sector.Name == "Finance"));
    }

    [Fact]
    public async Task Sector_names_are_unique_regardless_of_case()
    {
        var created = await Sectors.CreateAsync(new SectorInput { Name = "Aviation" });
        var duplicate = await Sectors.CreateAsync(new SectorInput { Name = "AVIATION" });

        Assert.True(created.IsSuccess);
        Assert.Equal(ErrorKind.Conflict, duplicate.Error?.Kind);
    }

    [Fact]
    public async Task A_new_sector_gets_an_icon_that_suits_its_name_unless_one_is_picked()
    {
        var suggested = (await Sectors.CreateAsync(new SectorInput { Name = "Aviation" })).Value;
        var picked = (await Sectors.CreateAsync(new SectorInput { Name = "Shipping", Icon = SectorIcon.Logistics })).Value;

        var sectors = await Sectors.ListAsync();
        Assert.Equal(SectorIcon.Aviation, sectors.Single(sector => sector.Id == suggested).Icon);
        Assert.Equal(SectorIcon.Logistics, sectors.Single(sector => sector.Id == picked).Icon);
    }

    [Fact]
    public async Task Editing_a_sector_keeps_its_icon_unless_another_is_picked()
    {
        var tourism = _brief.Sectors["Tourism"];

        Assert.True((await Sectors.UpdateAsync(tourism, new SectorInput { Name = "Travel" })).IsSuccess);
        Assert.Equal(new SectorSummary(tourism, "Travel", SectorIcon.Tourism), (await Sectors.ListAsync()).Single(sector => sector.Id == tourism));

        Assert.True((await Sectors.UpdateAsync(tourism, new SectorInput { Name = "Travel", Icon = SectorIcon.Aviation })).IsSuccess);
        Assert.Equal(SectorIcon.Aviation, (await Sectors.ListAsync()).Single(sector => sector.Id == tourism).Icon);
    }

    [Fact]
    public async Task Turns_down_an_icon_that_does_not_exist()
    {
        var outcome = await Sectors.CreateAsync(new SectorInput { Name = "Aviation", Icon = (SectorIcon)999 });

        Assert.Equal(ErrorKind.Validation, outcome.Error?.Kind);
    }

    [Fact]
    public async Task Only_unused_sectors_can_be_deleted()
    {
        var refused = await Sectors.DeleteAsync(_brief.Restaurants);
        var deleted = await Sectors.DeleteAsync(_brief.Sectors["Tourism"]);

        Assert.Equal(ErrorKind.Conflict, refused.Error?.Kind);
        Assert.True(deleted.IsSuccess);
    }
}
