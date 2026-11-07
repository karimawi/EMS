using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Reservations;

public interface IReservationService
{
    Task<IReadOnlyList<MeetingSummary>> ListAsync(MeetingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Cancels a confirmed meeting, which frees up its room slot, investor and presenter for that hour.</summary>
    Task<Result> CancelAsync(int reservationId, string? reason, CancellationToken cancellationToken = default);

    /// <summary>Records how a confirmed meeting went: checked in, then a deal, a follow-up or no match.</summary>
    Task<Result> RecordOutcomeAsync(int reservationId, MeetingOutcome outcome, CancellationToken cancellationToken = default);
}

internal sealed class ReservationService(
    IEmsDbContextFactory dbFactory,
    IChangeNotifier notifier,
    TimeProvider clock,
    ILogger<ReservationService> logger) : IReservationService
{
    public async Task<IReadOnlyList<MeetingSummary>> ListAsync(MeetingQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.Reservations
            .Where(reservation => query.Status == null || reservation.Status == query.Status)
            .Where(reservation => query.HotelId == null || reservation.RoomSlot.ConferenceRoom.HotelId == query.HotelId)
            .Where(reservation => query.SectorId == null || reservation.SectorId == query.SectorId)
            .Where(reservation => query.InvestorId == null || reservation.InvestorId == query.InvestorId)
            .Where(reservation => query.PresenterId == null || reservation.PresenterId == query.PresenterId)
            .Where(reservation => query.ReservationId == null || reservation.Id == query.ReservationId)
            .Where(reservation => query.Day == null || reservation.RoomSlot.Date == query.Day)
            .InScheduleOrder()
            .Select(MeetingProjection.ToSummary)
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> CancelAsync(int reservationId, string? reason, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var reservation = await db.Reservations.FindAsync([reservationId], cancellationToken);
        if (reservation is null)
        {
            return Error.NotFound("The meeting");
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            return Error.Conflict("This meeting has already been cancelled.");
        }

        var cancelled = UnitOfWork.Apply(() => reservation.Cancel(reason, clock.GetUtcNow().UtcDateTime));
        if (!cancelled.IsSuccess)
        {
            return cancelled;
        }

        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (saved.IsSuccess)
        {
            notifier.Publish(DataArea.Reservations);
        }

        return saved;
    }

    public async Task<Result> RecordOutcomeAsync(int reservationId, MeetingOutcome outcome, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var reservation = await db.Reservations.FindAsync([reservationId], cancellationToken);
        if (reservation is null)
        {
            return Error.NotFound("The meeting");
        }

        if (reservation.Outcome == outcome)
        {
            return Result.Success();
        }

        var recorded = UnitOfWork.Apply(() => reservation.RecordOutcome(outcome, clock.GetUtcNow().UtcDateTime));
        if (!recorded.IsSuccess)
        {
            return recorded;
        }

        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (saved.IsSuccess)
        {
            notifier.Publish(DataArea.Reservations);
        }

        return saved;
    }
}
