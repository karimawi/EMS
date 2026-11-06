using Ems.Application.Abstractions;
using Ems.Domain.Matchmaking;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Scheduling;

/// <summary>A free room slot, along with its room and hotel.</summary>
internal sealed record OpenSlotRow(
    int SlotId,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int RoomId,
    string RoomName,
    int Capacity,
    int HotelId,
    string HotelName,
    string City,
    Guid? HotelIconId)
{
    public TimeRange Time => new(StartTime, EndTime);

    public OpenSlot ToOpenSlot() => new(SlotId, Time);
}

internal static class SlotQueries
{
    /// <summary>Slots with no confirmed reservation, optionally only the ones inside <c>[from, to]</c>.</summary>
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
                slot.ConferenceRoom.Hotel.City,
                slot.ConferenceRoom.Hotel.CustomIconId ?? slot.ConferenceRoom.Hotel.DetectedIconId))
            .ToListAsync(cancellationToken);
}
