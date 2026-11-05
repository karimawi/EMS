using Ems.Domain.Common;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;

namespace Ems.Domain.Participants;

/// <summary>A persisted <see cref="SectorWindow"/>: "interested in Finance between 10 AM and 1 PM".</summary>
public sealed class SectorAvailability : Entity
{
    private SectorAvailability()
    {
    }

    internal SectorAvailability(SectorWindow window)
    {
        SectorId = window.SectorId;
        StartTime = window.Time.Start;
        EndTime = window.Time.End;
    }

    public int SectorId { get; private set; }

    public Sector Sector { get; private set; } = null!;

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public SectorWindow Window => new(SectorId, new TimeRange(StartTime, EndTime));
}
