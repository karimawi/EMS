using Ems.Application.Abstractions;
using Ems.Application.Hotels;
using Ems.Application.Reservations;
using Ems.Application.Sectors;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Dashboard;

public sealed record ParticipantReference(int Id, string Name);

/// <summary>How a set of meetings went.</summary>
public sealed record OutcomeTally(int Meetings, int Held, int DealInterest, int FollowUps, int NoMatch)
{
    public static readonly OutcomeTally None = new(0, 0, 0, 0, 0);

    /// <summary>Meetings with a result: a deal, a follow-up or no match.</summary>
    public int WithResult => DealInterest + FollowUps + NoMatch;

    /// <summary>Deals and follow-ups out of the meetings with a result, or <see langword="null"/> before there are any.</summary>
    public double? InterestRate => WithResult == 0 ? null : (double)(DealInterest + FollowUps) / WithResult;

    public static OutcomeTally Of(IEnumerable<MeetingSummary> meetings)
    {
        ArgumentNullException.ThrowIfNull(meetings);
        var outcomes = meetings.Where(meeting => meeting.Status == ReservationStatus.Confirmed).Select(meeting => meeting.Outcome).ToList();
        return new OutcomeTally(
            outcomes.Count,
            outcomes.Count(outcome => outcome.IsHeld()),
            outcomes.Count(outcome => outcome == MeetingOutcome.DealInterest),
            outcomes.Count(outcome => outcome == MeetingOutcome.FollowUp),
            outcomes.Count(outcome => outcome == MeetingOutcome.NoMatch));
    }
}

/// <summary>How the meetings in one sector went.</summary>
public sealed record SectorInterest(int SectorId, string Name, SectorIcon Icon, OutcomeTally Tally);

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

    /// <summary>Every slot is one meeting long, so room-hours are slots times the length of a meeting.</summary>
    public double RoomHours => SlotCount * MeetingPolicy.Duration.TotalHours;

    public double BookedRoomHours => BookedSlotCount * MeetingPolicy.Duration.TotalHours;

    /// <summary>Booked room-hours out of all the room-hours on offer.</summary>
    public double RoomUtilization => RoomHours == 0 ? 0 : BookedRoomHours / RoomHours;

    public OutcomeTally Outcomes => OutcomeTally.Of(Meetings);

    /// <summary>The sectors with meetings, the ones drawing the most deals and follow-ups first.</summary>
    public IReadOnlyList<SectorInterest> SectorInterest =>
    [
        .. ConfirmedMeetings
            .GroupBy(meeting => (meeting.SectorId, meeting.SectorName))
            .Select(sector => new SectorInterest(
                sector.Key.SectorId,
                sector.Key.SectorName,
                Sectors.FirstOrDefault(usage => usage.Id == sector.Key.SectorId)?.Icon ?? default,
                OutcomeTally.Of(sector)))
            .OrderByDescending(sector => sector.Tally.DealInterest)
            .ThenByDescending(sector => sector.Tally.FollowUps)
            .ThenByDescending(sector => sector.Tally.Meetings)
            .ThenBy(sector => sector.Name, StringComparer.OrdinalIgnoreCase),
    ];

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
