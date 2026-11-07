using Ems.Domain.Matchmaking;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Application.Reservations;

/// <summary>A meeting with everything a schedule, an agenda or the report needs to show.</summary>
public sealed record MeetingSummary(
    int Id,
    TimeRange Time,
    int HotelId,
    string HotelName,
    int RoomId,
    string RoomName,
    int SectorId,
    string SectorName,
    int InvestorId,
    string InvestorName,
    string InvestorMobile,
    int PresenterId,
    string PresenterName,
    string PresenterMobile,
    ReservationStatus Status,
    string? Notes,
    DateTime CreatedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    MeetingOutcome Outcome = MeetingOutcome.Scheduled,
    string? InvestorEmail = null,
    string? PresenterEmail = null,
    Guid? InvestorIconId = null,
    Guid? PresenterIconId = null);

/// <summary>Filters for listing meetings. Anything left unset matches everything.</summary>
public sealed record MeetingQuery
{
    public static readonly MeetingQuery Confirmed = new();

    public ReservationStatus? Status { get; init; } = ReservationStatus.Confirmed;

    public int? HotelId { get; init; }

    public int? SectorId { get; init; }

    public int? InvestorId { get; init; }

    public int? PresenterId { get; init; }

    public int? ReservationId { get; init; }

    /// <summary>Only the meetings on this day of the event.</summary>
    public DateOnly? Day { get; init; }
}

public sealed record BookingRequest(int InvestorId, int PresenterId, int SectorId, int SlotId, string? Notes = null);

/// <summary>An hour that can be booked for the chosen investor and sector, with who could present and where.</summary>
public sealed record TimeOption(TimeRange Time, IReadOnlyList<PresenterOption> Presenters, IReadOnlyList<HotelOption> Hotels)
{
    public int RoomCount => Hotels.Sum(hotel => hotel.Rooms.Count);
}

/// <summary>A presenter who fits the hour. <see cref="MeetingCount"/> helps the organizer spread meetings fairly.</summary>
public sealed record PresenterOption(int Id, string Name, string Mobile, Guid? IconId, int MeetingCount);

public sealed record HotelOption(int Id, string Name, string City, Guid? IconId, IReadOnlyList<RoomOption> Rooms);

public sealed record RoomOption(int SlotId, int RoomId, string Name, int Capacity);

/// <summary>
/// A time a booked meeting could move to, with the rooms free then. The meeting's own slot is one of them, marked
/// <see cref="IsCurrent"/>, so a change of room alone is possible too.
/// </summary>
public sealed record MoveOption(TimeRange Time, IReadOnlyList<HotelOption> Hotels, bool IsCurrent);

/// <summary>A presenter who offers the sector but can't meet the investor at any open hour, and a sentence saying why.</summary>
public sealed record MissedPresenter(int Id, string Name, Guid? IconId, MissReason Reason, string Why);

public sealed record BookingFailure(BookingRequest Request, string Reason);

public sealed record BatchBookingResult(IReadOnlyList<int> ReservationIds, IReadOnlyList<BookingFailure> Failures);

/// <summary>A meeting the auto-scheduler suggests, ready to go through as a <see cref="BookingRequest"/>.</summary>
public sealed record ProposedMeeting(
    BookingRequest Request, TimeRange Time, string InvestorName, string PresenterName, string SectorName, string HotelName, string RoomName);
