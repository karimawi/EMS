namespace Ems.Domain.Reservations;

public enum ReservationStatus
{
    /// <summary>The meeting is on. Its room slot, investor and presenter are all taken for that hour.</summary>
    Confirmed,

    /// <summary>The meeting was called off. We keep the record for history, but it doesn't block anything.</summary>
    Cancelled,
}
