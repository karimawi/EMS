using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Application.Scheduling;
using Ems.Domain.Hotels;
using Ems.Domain.Matchmaking;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Reservations;

/// <summary>Pairs investors with presenters and rooms, and books the meetings.</summary>
public interface IBookingService
{
    /// <summary>
    /// The hours when the investor could meet a presenter about the sector, each with the presenters who'd fit and the
    /// free rooms in each hotel. Everything it returns could be booked at the moment you asked.
    /// </summary>
    Task<Result<IReadOnlyList<TimeOption>>> FindOptionsAsync(int investorId, int sectorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The presenters who offer the sector but can't meet the investor at any open hour, each with the reason. With
    /// <see cref="FindOptionsAsync"/>, that accounts for every presenter in the sector.
    /// </summary>
    Task<Result<IReadOnlyList<MissedPresenter>>> ExplainMissesAsync(int investorId, int sectorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// How each hotel fits with where the investor and the presenter are just before and just after <paramref name="time"/>,
    /// by hotel id. A hotel either of them is already in is recommended; one that makes them change hotels back to back
    /// gets a warning. Hotels with nothing to say are left out.
    /// </summary>
    Task<IReadOnlyDictionary<int, TravelNote>> CheckTravelAsync(
        int investorId, int presenterId, TimeRange time, CancellationToken cancellationToken = default);

    /// <summary>Checks every rule again against the latest data, then confirms the meeting.</summary>
    Task<Result<int>> BookAsync(BookingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Books several meetings in one transaction. Any request that breaks a rule is skipped, with the reason.</summary>
    Task<BatchBookingResult> BookManyAsync(IReadOnlyCollection<BookingRequest> requests, CancellationToken cancellationToken = default);

    /// <summary>The meetings the auto-scheduler would add to the current schedule. Nothing gets saved.</summary>
    Task<IReadOnlyList<ProposedMeeting>> ProposeScheduleAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The times, on any day, a confirmed meeting could move to: both people open to its sector and free apart from
    /// this meeting, and a room free. Its current slot is included, so it can change room at the same time.
    /// </summary>
    Task<Result<IReadOnlyList<MoveOption>>> FindMoveOptionsAsync(int reservationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a confirmed meeting to another slot and saves its notes, after checking every rule again against the
    /// latest data. Who's meeting and what about can't change.
    /// </summary>
    Task<Result> MoveAsync(int reservationId, int slotId, string? notes, CancellationToken cancellationToken = default);
}

internal sealed class BookingService(
    IEmsDbContextFactory dbFactory,
    IChangeNotifier notifier,
    TimeProvider clock,
    ILogger<BookingService> logger) : IBookingService
{
    public async Task<Result<IReadOnlyList<TimeOption>>> FindOptionsAsync(
        int investorId, int sectorId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var market = await LoadMarketAsync(db, investorId, sectorId, cancellationToken);
        if (!market.IsSuccess)
        {
            return market.Error;
        }

        var (investor, presenters, openSlots) = market.Value;
        var options = MatchFinder.FindOptions(investor, sectorId, presenters, openSlots.Select(slot => slot.ToOpenSlot()));

        var matchedIds = options.SelectMany(option => option.PresenterIds).Distinct().ToList();
        var contacts = await db.Presenters
            .Where(presenter => matchedIds.Contains(presenter.Id))
            .Select(presenter => new { presenter.Id, presenter.Name, presenter.Mobile, IconId = presenter.CustomIconId ?? presenter.DetectedIconId })
            .ToDictionaryAsync(presenter => presenter.Id, cancellationToken);
        var meetingCounts = presenters.ToDictionary(agenda => agenda.ParticipantId, agenda => agenda.Meetings.Count);
        var slots = openSlots.ToDictionary(slot => slot.SlotId);

        IReadOnlyList<TimeOption> times =
        [
            .. options.Select(option => new TimeOption(
                option.Time,
                [
                    .. option.PresenterIds
                        .Select(id => new PresenterOption(id, contacts[id].Name, contacts[id].Mobile, contacts[id].IconId, meetingCounts[id]))
                        .OrderBy(presenter => presenter.MeetingCount)
                        .ThenBy(presenter => presenter.Name),
                ],
                [
                    .. option.SlotIds
                        .Select(id => slots[id])
                        .GroupBy(slot => slot.HotelId)
                        .Select(hotel => new HotelOption(
                            hotel.Key,
                            hotel.First().HotelName,
                            hotel.First().City,
                            hotel.First().HotelIconId,
                            [.. hotel.OrderBy(slot => slot.RoomName).Select(slot => new RoomOption(slot.SlotId, slot.RoomId, slot.RoomName, slot.Capacity))]))
                        .OrderBy(hotel => hotel.Name),
                ])),
        ];
        return Result.Success(times);
    }

    public async Task<Result<IReadOnlyList<MissedPresenter>>> ExplainMissesAsync(
        int investorId, int sectorId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var market = await LoadMarketAsync(db, investorId, sectorId, cancellationToken);
        if (!market.IsSuccess)
        {
            return market.Error;
        }

        var (investor, presenters, openSlots) = market.Value;
        var misses = MatchFinder.ExplainMisses(investor, sectorId, presenters, openSlots.Select(slot => slot.ToOpenSlot()));

        var missedIds = misses.Select(miss => miss.PresenterId).ToList();
        var contacts = await db.Presenters
            .Where(presenter => missedIds.Contains(presenter.Id))
            .Select(presenter => new { presenter.Id, presenter.Name, IconId = presenter.CustomIconId ?? presenter.DetectedIconId })
            .ToDictionaryAsync(presenter => presenter.Id, cancellationToken);
        var investorName = await db.Investors.Where(row => row.Id == investorId).Select(row => row.Name).SingleAsync(cancellationToken);
        var sectorName = await db.Sectors.Where(sector => sector.Id == sectorId).Select(sector => sector.Name).SingleAsync(cancellationToken);
        var agendas = presenters.ToDictionary(agenda => agenda.ParticipantId);

        IReadOnlyList<MissedPresenter> explained =
        [
            .. misses
                .Select(miss =>
                {
                    var contact = contacts[miss.PresenterId];
                    var why = MissExplanations.Describe(miss, investor, agendas[miss.PresenterId], sectorId, new MatchNames(investorName, contact.Name, sectorName));
                    return new MissedPresenter(contact.Id, contact.Name, contact.IconId, miss.Reason, why);
                })
                .OrderBy(presenter => presenter.Name),
        ];
        return Result.Success(explained);
    }

    public async Task<IReadOnlyDictionary<int, TravelNote>> CheckTravelAsync(
        int investorId, int presenterId, TimeRange time, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var meetings = await db.Reservations
            .Where(reservation => reservation.Status == ReservationStatus.Confirmed
                && (reservation.InvestorId == investorId || reservation.PresenterId == presenterId))
            .Select(reservation => new
            {
                reservation.InvestorId,
                reservation.PresenterId,
                reservation.RoomSlot.Date,
                reservation.RoomSlot.StartTime,
                reservation.RoomSlot.EndTime,
                reservation.RoomSlot.ConferenceRoom.HotelId,
            })
            .ToListAsync(cancellationToken);
        var hotelNames = await db.Hotels.ToDictionaryAsync(hotel => hotel.Id, hotel => hotel.Name, cancellationToken);
        var investorName = await db.Investors.Where(investor => investor.Id == investorId).Select(investor => investor.Name).SingleOrDefaultAsync(cancellationToken);
        var presenterName = await db.Presenters.Where(presenter => presenter.Id == presenterId).Select(presenter => presenter.Name).SingleOrDefaultAsync(cancellationToken);

        List<Whereabouts> WhereaboutsOf(Func<int, int, bool> isTheirs) =>
        [
            .. meetings
                .Where(meeting => isTheirs(meeting.InvestorId, meeting.PresenterId))
                .Select(meeting => new Whereabouts(new TimeRange(meeting.Date, meeting.StartTime, meeting.EndTime), meeting.HotelId)),
        ];

        var investorWhereabouts = WhereaboutsOf((investor, _) => investor == investorId);
        var presenterWhereabouts = WhereaboutsOf((_, presenter) => presenter == presenterId);
        return hotelNames.Keys
            .Select(hotelId => (HotelId: hotelId, Note: TravelNotes.Describe(
                [
                    (investorName ?? "The investor", TravelCheck.Check(investorWhereabouts, time, hotelId)),
                    (presenterName ?? "The presenter", TravelCheck.Check(presenterWhereabouts, time, hotelId)),
                ],
                time,
                hotelNames)))
            .Where(hotel => hotel.Note.Fit != TravelFit.Unaffected)
            .ToDictionary(hotel => hotel.HotelId, hotel => hotel.Note);
    }

    /// <summary>The investor, the presenters who offer the sector, and the open room slots inside the investor's hours for it.</summary>
    private static async Task<Result<(ParticipantAgenda Investor, IReadOnlyList<ParticipantAgenda> Presenters, IReadOnlyList<OpenSlotRow> OpenSlots)>> LoadMarketAsync(
        IEmsDbContext db, int investorId, int sectorId, CancellationToken cancellationToken)
    {
        var investor = (await AgendaQueries.LoadAsync(db.Investors.Where(investor => investor.Id == investorId), cancellationToken))
            .SingleOrDefault();
        if (investor is null)
        {
            return Error.NotFound("The investor");
        }

        var windows = investor.Windows.Where(window => window.SectorId == sectorId).ToList();
        if (windows.Count == 0)
        {
            return Error.Validation("The investor is not interested in this sector any more. Refresh and choose again.");
        }

        var presenters = await AgendaQueries.LoadAsync(
            db.Presenters.Where(presenter => presenter.Availability.Any(window => window.SectorId == sectorId)), cancellationToken);
        var openSlots = await SlotQueries.OpenSlotsAsync(
            db, cancellationToken, from: windows.Min(window => window.Time.Start), to: windows.Max(window => window.Time.End));
        return (investor, presenters, openSlots);
    }

    public async Task<Result<int>> BookAsync(BookingRequest request, CancellationToken cancellationToken = default)
    {
        var outcome = await BookManyAsync([request], cancellationToken);
        return outcome.Failures.Count == 0 ? outcome.ReservationIds[0] : Error.Conflict(outcome.Failures[0].Reason);
    }

    public async Task<BatchBookingResult> BookManyAsync(IReadOnlyCollection<BookingRequest> requests, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        if (requests.Count == 0)
        {
            return new BatchBookingResult([], []);
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var desk = await BookingDesk.OpenAsync(db, requests, cancellationToken);
        var nowUtc = clock.GetUtcNow().UtcDateTime;

        var booked = new List<(BookingRequest Request, Reservation Reservation)>();
        var failures = new List<BookingFailure>();
        foreach (var request in requests)
        {
            if (desk.FindProblem(request) is { } problem)
            {
                failures.Add(new BookingFailure(request, problem));
            }
            else
            {
                booked.Add((request, desk.Book(request, nowUtc)));
            }
        }

        if (booked.Count == 0)
        {
            return new BatchBookingResult([], failures);
        }

        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (!saved.IsSuccess)
        {
            return new BatchBookingResult([], [.. failures, .. booked.Select(entry => new BookingFailure(entry.Request, saved.Error.Message))]);
        }

        notifier.Publish(DataArea.Reservations);
        return new BatchBookingResult([.. booked.Select(entry => entry.Reservation.Id)], failures);
    }

    public async Task<IReadOnlyList<ProposedMeeting>> ProposeScheduleAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);

        var investors = await AgendaQueries.LoadAsync(db.Investors, cancellationToken);
        var presenters = await AgendaQueries.LoadAsync(db.Presenters, cancellationToken);
        var openSlots = await SlotQueries.OpenSlotsAsync(db, cancellationToken);

        var plan = AutoScheduler.Plan(investors, presenters, openSlots.Select(slot => slot.ToOpenSlot()));
        if (plan.Count == 0)
        {
            return [];
        }

        var investorNames = await db.Investors.ToDictionaryAsync(investor => investor.Id, investor => investor.Name, cancellationToken);
        var presenterNames = await db.Presenters.ToDictionaryAsync(presenter => presenter.Id, presenter => presenter.Name, cancellationToken);
        var sectorNames = await db.Sectors.ToDictionaryAsync(sector => sector.Id, sector => sector.Name, cancellationToken);
        var slots = openSlots.ToDictionary(slot => slot.SlotId);

        return
        [
            .. plan.Select(meeting => new ProposedMeeting(
                new BookingRequest(meeting.InvestorId, meeting.PresenterId, meeting.SectorId, meeting.SlotId),
                meeting.Time,
                investorNames[meeting.InvestorId],
                presenterNames[meeting.PresenterId],
                sectorNames[meeting.SectorId],
                slots[meeting.SlotId].HotelName,
                slots[meeting.SlotId].RoomName)),
        ];
    }

    public async Task<Result<IReadOnlyList<MoveOption>>> FindMoveOptionsAsync(int reservationId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var meeting = await LoadMovableAsync(db, reservationId, cancellationToken);
        if (!meeting.IsSuccess)
        {
            return meeting.Error;
        }

        var (current, investor, presenter) = meeting.Value;
        var openSlots = await SlotQueries.OpenSlotsAsync(db, cancellationToken);
        var currentSlot = await SlotQueries.SlotAsync(db, current.RoomSlotId, cancellationToken);
        IReadOnlyList<MoveOption> options =
        [
            .. openSlots
                .Where(slot => MeetingRules.CanMeet(investor, presenter, current.SectorId, slot.Time))
                .Append(currentSlot)
                .GroupBy(slot => slot.Time)
                .OrderBy(time => time.Key)
                .Select(time => new MoveOption(
                    time.Key,
                    [
                        .. time
                            .GroupBy(slot => slot.HotelId)
                            .Select(hotel => new HotelOption(
                                hotel.Key,
                                hotel.First().HotelName,
                                hotel.First().City,
                                hotel.First().HotelIconId,
                                [.. hotel.OrderBy(slot => slot.RoomName).Select(slot => new RoomOption(slot.SlotId, slot.RoomId, slot.RoomName, slot.Capacity))]))
                            .OrderBy(hotel => hotel.Name),
                    ],
                    time.Any(slot => slot.SlotId == current.RoomSlotId))),
        ];
        return Result.Success(options);
    }

    public async Task<Result> MoveAsync(int reservationId, int slotId, string? notes, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var meeting = await LoadMovableAsync(db, reservationId, cancellationToken);
        if (!meeting.IsSuccess)
        {
            return meeting.Error;
        }

        var (current, investor, presenter) = meeting.Value;
        var reservation = await db.Reservations
            .Include(entity => entity.Investor)
            .Include(entity => entity.Presenter)
            .SingleAsync(entity => entity.Id == reservationId, cancellationToken);
        if (slotId != reservation.RoomSlotId)
        {
            var slot = await db.RoomSlots.Include(entity => entity.ConferenceRoom).SingleOrDefaultAsync(entity => entity.Id == slotId, cancellationToken);
            if (slot is null)
            {
                return Error.NotFound("The room slot");
            }

            if (await db.Reservations.AnyAsync(other => other.RoomSlotId == slotId && other.Status == ReservationStatus.Confirmed, cancellationToken))
            {
                return Error.Conflict($"{slot.ConferenceRoom.Name} is already booked on {slot.Time.ToDisplayStringWithDay()}.");
            }

            if (MeetingRules.FindConflict(investor, presenter, current.SectorId, slot.Time) is { } conflict)
            {
                return Error.Conflict(Describe(conflict, current.InvestorName, current.PresenterName, current.SectorName, slot.Time));
            }

            var moved = UnitOfWork.Apply(() => reservation.MoveTo(slot));
            if (!moved.IsSuccess)
            {
                return moved;
            }
        }

        var noted = UnitOfWork.Apply(() => reservation.UpdateNotes(notes));
        if (!noted.IsSuccess)
        {
            return noted;
        }

        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (saved.IsSuccess)
        {
            notifier.Publish(DataArea.Reservations);
        }

        return saved;
    }

    /// <summary>
    /// A confirmed meeting that hasn't taken place yet, with both people's agendas minus the meeting itself, which is
    /// what a new time gets checked against.
    /// </summary>
    private static async Task<Result<(MovableMeeting Meeting, ParticipantAgenda Investor, ParticipantAgenda Presenter)>> LoadMovableAsync(
        IEmsDbContext db, int reservationId, CancellationToken cancellationToken)
    {
        var meeting = await db.Reservations
            .Where(reservation => reservation.Id == reservationId)
            .Select(reservation => new MovableMeeting(
                reservation.Status,
                reservation.Outcome,
                reservation.InvestorId,
                reservation.Investor.Name,
                reservation.PresenterId,
                reservation.Presenter.Name,
                reservation.SectorId,
                reservation.Sector.Name,
                reservation.RoomSlotId,
                reservation.RoomSlot.Date,
                reservation.RoomSlot.StartTime,
                reservation.RoomSlot.EndTime))
            .SingleOrDefaultAsync(cancellationToken);
        if (meeting is null)
        {
            return Error.NotFound("The meeting");
        }

        if (meeting.Status == ReservationStatus.Cancelled)
        {
            return Error.Validation("This meeting was cancelled, so it can't be moved. Book a new one instead.");
        }

        if (meeting.Outcome.IsHeld())
        {
            return Error.Validation("This meeting has already taken place, so it can't be moved. If it was checked in by mistake, set it back to Scheduled first.");
        }

        var investor = (await AgendaQueries.LoadAsync(db.Investors.Where(investor => investor.Id == meeting.InvestorId), cancellationToken)).Single();
        var presenter = (await AgendaQueries.LoadAsync(db.Presenters.Where(presenter => presenter.Id == meeting.PresenterId), cancellationToken)).Single();
        return (meeting, investor.Without(meeting.PresenterId, meeting.Time), presenter.Without(meeting.InvestorId, meeting.Time));
    }

    private sealed record MovableMeeting(
        ReservationStatus Status,
        MeetingOutcome Outcome,
        int InvestorId,
        string InvestorName,
        int PresenterId,
        string PresenterName,
        int SectorId,
        string SectorName,
        int RoomSlotId,
        DateOnly Date,
        TimeOnly StartTime,
        TimeOnly EndTime)
    {
        public TimeRange Time => new(Date, StartTime, EndTime);
    }

    private static string Describe(MeetingConflict conflict, string investor, string presenter, string sector, TimeRange time) =>
        conflict switch
        {
            MeetingConflict.InvestorUnavailable => $"{investor} is not available for {sector} on {time.ToDisplayStringWithDay()}.",
            MeetingConflict.PresenterUnavailable => $"{presenter} is not available for {sector} on {time.ToDisplayStringWithDay()}.",
            MeetingConflict.InvestorBusy => $"{investor} already has a meeting that overlaps {time.ToDisplayStringWithDay()}.",
            MeetingConflict.PresenterBusy => $"{presenter} already has a meeting that overlaps {time.ToDisplayStringWithDay()}.",
            MeetingConflict.AlreadyMeeting => $"{investor} and {presenter} already have a meeting together.",
            _ => throw new ArgumentOutOfRangeException(nameof(conflict), conflict, "Unknown meeting conflict."),
        };

    /// <summary>
    /// The current state of everyone and everything a batch touches. We update it after each booking, so later
    /// requests in the batch get checked against the earlier ones.
    /// </summary>
    private sealed class BookingDesk(
        IEmsDbContext db,
        Dictionary<int, Investor> investors,
        Dictionary<int, Presenter> presenters,
        Dictionary<int, RoomSlot> slots,
        HashSet<int> occupiedSlots,
        Dictionary<int, string> sectors,
        Dictionary<int, ParticipantAgenda> investorAgendas,
        Dictionary<int, ParticipantAgenda> presenterAgendas)
    {
        public static async Task<BookingDesk> OpenAsync(IEmsDbContext db, IReadOnlyCollection<BookingRequest> requests, CancellationToken cancellationToken)
        {
            var investorIds = requests.Select(request => request.InvestorId).Distinct().ToList();
            var presenterIds = requests.Select(request => request.PresenterId).Distinct().ToList();
            var slotIds = requests.Select(request => request.SlotId).Distinct().ToList();
            var sectorIds = requests.Select(request => request.SectorId).Distinct().ToList();

            // These need tracking, because confirming a reservation renews both participants' concurrency stamps.
            var investors = await db.Investors.Where(investor => investorIds.Contains(investor.Id)).ToDictionaryAsync(investor => investor.Id, cancellationToken);
            var presenters = await db.Presenters.Where(presenter => presenterIds.Contains(presenter.Id)).ToDictionaryAsync(presenter => presenter.Id, cancellationToken);
            var slots = await db.RoomSlots
                .Include(slot => slot.ConferenceRoom)
                .Where(slot => slotIds.Contains(slot.Id))
                .ToDictionaryAsync(slot => slot.Id, cancellationToken);
            var occupied = await db.Reservations
                .Where(reservation => slotIds.Contains(reservation.RoomSlotId) && reservation.Status == ReservationStatus.Confirmed)
                .Select(reservation => reservation.RoomSlotId)
                .ToListAsync(cancellationToken);
            var sectors = await db.Sectors.Where(sector => sectorIds.Contains(sector.Id)).ToDictionaryAsync(sector => sector.Id, sector => sector.Name, cancellationToken);
            var investorAgendas = await AgendaQueries.LoadAsync(db.Investors.Where(investor => investorIds.Contains(investor.Id)), cancellationToken);
            var presenterAgendas = await AgendaQueries.LoadAsync(db.Presenters.Where(presenter => presenterIds.Contains(presenter.Id)), cancellationToken);

            return new BookingDesk(
                db,
                investors,
                presenters,
                slots,
                [.. occupied],
                sectors,
                investorAgendas.ToDictionary(agenda => agenda.ParticipantId),
                presenterAgendas.ToDictionary(agenda => agenda.ParticipantId));
        }

        /// <summary>Why the request can't be booked right now, or <see langword="null"/> if it can.</summary>
        public string? FindProblem(BookingRequest request)
        {
            if (!investors.TryGetValue(request.InvestorId, out var investor)) return "The investor no longer exists.";
            if (!presenters.TryGetValue(request.PresenterId, out var presenter)) return "The presenter no longer exists.";
            if (!slots.TryGetValue(request.SlotId, out var slot)) return "The room slot no longer exists.";
            if (!sectors.TryGetValue(request.SectorId, out var sector)) return "The sector no longer exists.";
            if (occupiedSlots.Contains(slot.Id)) return $"{slot.ConferenceRoom.Name} is already booked on {slot.Time.ToDisplayStringWithDay()}.";

            var conflict = MeetingRules.FindConflict(
                investorAgendas[investor.Id], presenterAgendas[presenter.Id], request.SectorId, slot.Time);
            return conflict is { } reason ? Describe(reason, investor.Name, presenter.Name, sector, slot.Time) : null;
        }

        public Reservation Book(BookingRequest request, DateTime nowUtc)
        {
            var slot = slots[request.SlotId];
            investorAgendas[request.InvestorId].Add(new BookedMeeting(request.PresenterId, request.SectorId, slot.Time));
            presenterAgendas[request.PresenterId].Add(new BookedMeeting(request.InvestorId, request.SectorId, slot.Time));
            occupiedSlots.Add(slot.Id);

            var reservation = Reservation.Confirm(
                investors[request.InvestorId], presenters[request.PresenterId], slot, request.SectorId, request.Notes, nowUtc);
            db.Reservations.Add(reservation);
            return reservation;
        }
    }
}
