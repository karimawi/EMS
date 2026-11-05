using Ems.Application.Common;
using Ems.Application.Sectors;
using Ems.Application.Tests.Support;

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

        Assert.Equal(new SectorUsage(_brief.Restaurants, "Restaurants", 1, 1, 0), usage.Single(sector => sector.Name == "Restaurants"));
        Assert.Equal(new SectorUsage(_brief.Finance, "Finance", 1, 0, 0), usage.Single(sector => sector.Name == "Finance"));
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
    public async Task Only_unused_sectors_can_be_deleted()
    {
        var refused = await Sectors.DeleteAsync(_brief.Restaurants);
        var deleted = await Sectors.DeleteAsync(_brief.Sectors["Tourism"]);

        Assert.Equal(ErrorKind.Conflict, refused.Error?.Kind);
        Assert.True(deleted.IsSuccess);
    }
}
