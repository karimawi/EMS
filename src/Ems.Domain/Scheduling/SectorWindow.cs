namespace Ems.Domain.Scheduling;

/// <summary>A participant's willingness to meet about one sector during a window of time.</summary>
public sealed record SectorWindow(int SectorId, TimeRange Time)
{
    /// <summary>
    /// Merges overlapping or touching windows of the same sector (Finance 10–12 + Finance 11–1 → Finance 10–1),
    /// so a meeting that straddles two entries is still recognized as covered.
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
