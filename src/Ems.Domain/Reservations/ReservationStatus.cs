namespace Ems.Domain.Reservations;

public enum ReservationStatus
{
    /// <summary>The meeting will take place; its room slot, investor and presenter are occupied for the hour.</summary>
    Confirmed,

    /// <summary>The meeting was called off; the record is kept for history but blocks nothing.</summary>
    Cancelled,
}
