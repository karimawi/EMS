using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Scheduling;

public sealed class SectorWindowTests
{
    private const int Finance = 1;
    private const int Retail = 2;

    [Fact]
    public void Normalize_merges_windows_of_the_same_sector_only()
    {
        var normalized = SectorWindow.Normalize(
        [
            new(Retail, Between(16, 20)),
            new(Finance, Between(10, 12)),
            new(Finance, Between(11, 13)),
            new(Retail, Between(10, 12)),
        ]);

        Assert.Equal(
            [
                new SectorWindow(Finance, Between(10, 13)),
                new SectorWindow(Retail, Between(10, 12)),
                new SectorWindow(Retail, Between(16, 20)),
            ],
            normalized);
    }

    [Fact]
    public void Covers_requires_the_same_sector_and_the_whole_hour()
    {
        var window = new SectorWindow(Finance, Between(10, 13));

        Assert.True(window.Covers(Finance, Hour(12)));
        Assert.False(window.Covers(Retail, Hour(12)));
        Assert.False(window.Covers(Finance, Hour(12, 30)));
    }
}
