namespace Ems.Domain.Scheduling;

/// <summary>A confirmed meeting from one participant's point of view: who it's with, what it's about, and when.</summary>
public sealed record BookedMeeting(int CounterpartId, int SectorId, TimeRange Time);
