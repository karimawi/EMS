namespace Ems.Domain.Scheduling;

/// <summary>A participant being open to meeting about one sector during a stretch of one day.</summary>
public sealed record SectorWindow(int SectorId, TimeRange Time)
{
    /// <summary>
    /// Merges overlapping or touching windows for the same sector on the same day, so Finance 10-12 plus Finance 11-1
    /// becomes Finance 10-1. That way a meeting that spans two of the original entries still counts as covered.
    /// </summary>
    public static IReadOnlyList<SectorWindow> Normalize(IEnumerable<SectorWindow> windows)
    {
        ArgumentNullException.ThrowIfNull(windows);

        return windows
            .GroupBy(window => window.SectorId)
            .OrderBy(sector => sector.Key)
            .SelectMany(sector => TimeRange
                .Merge(sector.Select(window => window.Time))
                .Select(time => new SectorWindow(sector.Key, time)))
            .ToList();
    }

    public bool Covers(int sectorId, TimeRange time) => SectorId == sectorId && Time.Contains(time);
}
