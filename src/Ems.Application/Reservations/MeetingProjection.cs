using System.Linq.Expressions;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Application.Reservations;

/// <summary>The one translation of a reservation into a <see cref="MeetingSummary"/>, shared by every query.</summary>
internal static class MeetingProjection
{
    public static readonly Expression<Func<Reservation, MeetingSummary>> ToSummary = reservation => new MeetingSummary(
        reservation.Id,
        new TimeRange(reservation.RoomSlot.StartTime, reservation.RoomSlot.EndTime),
        reservation.RoomSlot.ConferenceRoom.HotelId,
        reservation.RoomSlot.ConferenceRoom.Hotel.Name,
        reservation.RoomSlot.ConferenceRoomId,
        reservation.RoomSlot.ConferenceRoom.Name,
        reservation.SectorId,
        reservation.Sector.Name,
        reservation.InvestorId,
        reservation.Investor.Name,
        reservation.Investor.Mobile,
        reservation.PresenterId,
        reservation.Presenter.Name,
        reservation.Presenter.Mobile,
        reservation.Status,
        reservation.Notes,
        reservation.CreatedAtUtc,
        reservation.CancelledAtUtc,
        reservation.CancellationReason);

    /// <summary>Chronological, then by venue: the order a schedule is read in.</summary>
    public static IOrderedQueryable<Reservation> InScheduleOrder(this IQueryable<Reservation> reservations) =>
        reservations
            .OrderBy(reservation => reservation.RoomSlot.StartTime)
            .ThenBy(reservation => reservation.RoomSlot.ConferenceRoom.Hotel.Name)
            .ThenBy(reservation => reservation.RoomSlot.ConferenceRoom.Name);
}
