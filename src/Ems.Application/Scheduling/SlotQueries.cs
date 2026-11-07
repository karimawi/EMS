using Ems.Application.Abstractions;
using Ems.Domain.Hotels;
using Ems.Domain.Matchmaking;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Scheduling;

/// <summary>A room slot, along with its room and hotel.</summary>
internal sealed record OpenSlotRow(
    int SlotId,
    DateOnly Date,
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
    public TimeRange Time => new(Date, StartTime, EndTime);

    public OpenSlot ToOpenSlot() => new(SlotId, Time);
}

internal static class SlotQueries
{
    /// <summary>
    /// Slots with no confirmed reservation, optionally only the ones whose hours fall inside <c>[from, to]</c> on any
    /// day. That's only a first cut: the scheduling rules then match slots to people day by day.
    /// </summary>
    public static Task<List<OpenSlotRow>> OpenSlotsAsync(
        IEmsDbContext db, CancellationToken cancellationToken, TimeOnly? from = null, TimeOnly? to = null) =>
        Rows(db.RoomSlots
            .Where(slot => !slot.Reservations.Any(reservation => reservation.Status == ReservationStatus.Confirmed))
            .Where(slot => from == null || slot.StartTime >= from)
            .Where(slot => to == null || slot.EndTime <= to))
            .ToListAsync(cancellationToken);

    /// <summary>One slot, taken or not, along with its room and hotel.</summary>
    public static Task<OpenSlotRow> SlotAsync(IEmsDbContext db, int slotId, CancellationToken cancellationToken) =>
        Rows(db.RoomSlots.Where(slot => slot.Id == slotId)).SingleAsync(cancellationToken);

    private static IQueryable<OpenSlotRow> Rows(IQueryable<RoomSlot> slots) =>
        slots
            .AsNoTracking()
            .Select(slot => new OpenSlotRow(
                slot.Id,
                slot.Date,
                slot.StartTime,
                slot.EndTime,
                slot.ConferenceRoomId,
                slot.ConferenceRoom.Name,
                slot.ConferenceRoom.Capacity,
                slot.ConferenceRoom.HotelId,
                slot.ConferenceRoom.Hotel.Name,
                slot.ConferenceRoom.Hotel.City,
                slot.ConferenceRoom.Hotel.CustomIconId ?? slot.ConferenceRoom.Hotel.DetectedIconId));
}
