using Ems.Application.Abstractions;
using Ems.Application.Hotels;
using Ems.Application.Reservations;
using Ems.Application.Sectors;
using Ems.Domain.Reservations;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Dashboard;

public sealed record ParticipantReference(int Id, string Name);

/// <summary>The event as an organizer sees it: capacity, demand, the gaps, and what to do next.</summary>
public sealed record DashboardSnapshot(
    IReadOnlyList<HotelSummary> Hotels,
    IReadOnlyList<SectorUsage> Sectors,
    IReadOnlyList<MeetingSummary> Meetings,
    int InvestorCount,
    int PresenterCount,
    IReadOnlyList<ParticipantReference> InvestorsWithoutMeetings,
    IReadOnlyList<ParticipantReference> PresentersWithoutMeetings,
    int SchedulableMeetings)
{
    public int RoomCount => Hotels.Sum(hotel => hotel.RoomCount);

    public int SlotCount => Hotels.Sum(hotel => hotel.SlotCount);

    public int BookedSlotCount => Hotels.Sum(hotel => hotel.BookedSlotCount);

    public double Occupancy => SlotCount == 0 ? 0 : (double)BookedSlotCount / SlotCount;

    public IEnumerable<MeetingSummary> ConfirmedMeetings => Meetings.Where(meeting => meeting.Status == ReservationStatus.Confirmed);

    public int CancelledCount => Meetings.Count(meeting => meeting.Status == ReservationStatus.Cancelled);
}

public interface IDashboardService
{
    Task<DashboardSnapshot> GetAsync(CancellationToken cancellationToken = default);
}

internal sealed class DashboardService(
    IEmsDbContextFactory dbFactory,
    IHotelService hotels,
    ISectorService sectors,
    IReservationService reservations,
    IBookingService booking) : IDashboardService
{
    public async Task<DashboardSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        // Each service opens its own unit of work, so these reads don't depend on each other and can run in parallel.
        var hotelsTask = hotels.ListAsync(cancellationToken);
        var sectorsTask = sectors.ListUsageAsync(cancellationToken);
        var meetingsTask = reservations.ListAsync(new MeetingQuery { Status = null }, cancellationToken);
        var proposalTask = booking.ProposeScheduleAsync(cancellationToken);
        var investorsTask = LoadParticipationAsync(db => db.Investors, cancellationToken);
        var presentersTask = LoadParticipationAsync(db => db.Presenters, cancellationToken);
        await Task.WhenAll(hotelsTask, sectorsTask, meetingsTask, proposalTask, investorsTask, presentersTask);

        var (investorCount, idleInvestors) = await investorsTask;
        var (presenterCount, idlePresenters) = await presentersTask;
        return new DashboardSnapshot(
            await hotelsTask,
            [.. (await sectorsTask).Where(sector => sector.InUse)],
            await meetingsTask,
            investorCount,
            presenterCount,
            idleInvestors,
            idlePresenters,
            (await proposalTask).Count);
    }

    /// <summary>How many participants there are in one role, and which of them still have no confirmed meeting.</summary>
    private async Task<(int Count, IReadOnlyList<ParticipantReference> WithoutMeetings)> LoadParticipationAsync<TParticipant>(
        Func<IEmsDbContext, IQueryable<TParticipant>> participants, CancellationToken cancellationToken)
        where TParticipant : Domain.Participants.Participant
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var rows = await participants(db)
            .OrderBy(participant => participant.Name)
            .Select(participant => new
            {
                participant.Id,
                participant.Name,
                IsBooked = participant.Reservations.Any(reservation => reservation.Status == ReservationStatus.Confirmed),
            })
            .ToListAsync(cancellationToken);

        return (rows.Count, [.. rows.Where(row => !row.IsBooked).Select(row => new ParticipantReference(row.Id, row.Name))]);
    }
}
