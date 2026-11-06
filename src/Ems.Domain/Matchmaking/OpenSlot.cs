using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>A room slot that nobody has a confirmed booking for.</summary>
public sealed record OpenSlot(int SlotId, TimeRange Time);
