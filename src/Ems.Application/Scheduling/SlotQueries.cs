using Ems.Application.Abstractions;
using Ems.Domain.Matchmaking;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Scheduling;

/// <summary>A free room slot with the room and hotel it belongs to.</summary>
internal sealed record OpenSlotRow(
    int SlotId, TimeOnly StartTime, TimeOnly EndTime, int RoomId, string RoomName, int Capacity, int HotelId, string HotelName, string City)
{
    public TimeRange Time => new(StartTime, EndTime);

    public OpenSlot ToOpenSlot() => new(SlotId, Time);
}

internal static class SlotQueries
{
    /// <summary>Slots without a confirmed reservation, optionally only those inside <c>[from, to]</c>.</summary>
    public static Task<List<OpenSlotRow>> OpenSlotsAsync(
        IEmsDbContext db, CancellationToken cancellationToken, TimeOnly? from = null, TimeOnly? to = null) =>
        db.RoomSlots
            .AsNoTracking()
            .Where(slot => !slot.Reservations.Any(reservation => reservation.Status == ReservationStatus.Confirmed))
            .Where(slot => from == null || slot.StartTime >= from)
            .Where(slot => to == null || slot.EndTime <= to)
            .Select(slot => new OpenSlotRow(
                slot.Id,
                slot.StartTime,
                slot.EndTime,
                slot.ConferenceRoomId,
                slot.ConferenceRoom.Name,
                slot.ConferenceRoom.Capacity,
                slot.ConferenceRoom.HotelId,
                slot.ConferenceRoom.Hotel.Name,
                slot.ConferenceRoom.Hotel.City))
            .ToListAsync(cancellationToken);
}
