using Ems.Domain.Common;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Domain.Hotels;

/// <summary>
/// One hour in a conference room, on one day of the event, that a meeting can use. We never store whether a slot is taken. It's taken while
/// it has a confirmed reservation, so there's nothing to keep in sync.
/// </summary>
public sealed class RoomSlot : Entity
{
    private readonly List<Reservation> _reservations = [];

    private RoomSlot()
    {
    }

    internal RoomSlot(TimeRange time)
    {
        Date = time.Day;
        StartTime = time.Start;
        EndTime = time.End;
    }

    public int ConferenceRoomId { get; private set; }

    public ConferenceRoom ConferenceRoom { get; private set; } = null!;

    /// <summary>The day of the event the slot is on.</summary>
    public DateOnly Date { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public TimeRange Time => new(Date, StartTime, EndTime);

    /// <summary>Every reservation ever made for this slot, including the cancelled ones.</summary>
    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();
}
