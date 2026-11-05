using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>A room slot with no confirmed reservation.</summary>
public sealed record OpenSlot(int SlotId, TimeRange Time);
