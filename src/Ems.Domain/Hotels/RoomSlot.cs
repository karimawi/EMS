using Ems.Domain.Common;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Domain.Hotels;

/// <summary>
/// One hour during which a conference room can host a meeting. A slot is occupied while it has a confirmed
/// reservation; that state is derived from the reservations, never stored twice.
/// </summary>
public sealed class RoomSlot : Entity
{
    private readonly List<Reservation> _reservations = [];

    private RoomSlot()
    {
    }

    internal RoomSlot(TimeRange time)
    {
        StartTime = time.Start;
        EndTime = time.End;
    }

    public int ConferenceRoomId { get; private set; }

    public ConferenceRoom ConferenceRoom { get; private set; } = null!;

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public TimeRange Time => new(StartTime, EndTime);

    /// <summary>Every reservation ever made for this slot, cancelled ones included.</summary>
    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();
}
