using Ems.Application.Sectors;
using Ems.Infrastructure.Persistence.Seeding;

namespace Ems.Infrastructure.Tests.Persistence;

public sealed class SectorCatalogTests
{
    [Fact]
    public void Each_starter_sector_has_the_icon_its_name_would_suggest()
    {
        // A sector somebody adds with the same name should look the same as the one we seed.
        Assert.All(SectorCatalog.Defaults, sector => Assert.Equal(sector.Icon, SectorIconSuggestions.Suggest(sector.Name)));
    }
}
