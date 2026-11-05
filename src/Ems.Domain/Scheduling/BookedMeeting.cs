namespace Ems.Domain.Scheduling;

/// <summary>A confirmed meeting seen from one participant's side: who with, about what, and when.</summary>
public sealed record BookedMeeting(int CounterpartId, int SectorId, TimeRange Time);
