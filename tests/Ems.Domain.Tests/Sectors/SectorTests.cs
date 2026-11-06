using Ems.Domain.Common;
using Ems.Domain.Sectors;

namespace Ems.Domain.Tests.Sectors;

public sealed class SectorTests
{
    [Fact]
    public void A_sector_without_an_icon_gets_the_general_one()
    {
        Assert.Equal(SectorIcon.General, new Sector("Aviation").Icon);
    }

    [Fact]
    public void Turns_down_an_icon_that_does_not_exist()
    {
        var sector = new Sector("Aviation", SectorIcon.Aviation);

        Assert.Throws<DomainException>(() => sector.ChangeIcon((SectorIcon)999));
        Assert.Equal(SectorIcon.Aviation, sector.Icon);
    }
}
