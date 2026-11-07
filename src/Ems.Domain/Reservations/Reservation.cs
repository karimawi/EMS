using Ems.Domain.Common;
using Ems.Domain.Hotels;
using Ems.Domain.Participants;
using Ems.Domain.Sectors;

namespace Ems.Domain.Reservations;

/// <summary>A one-hour meeting between an investor and a presenter in one of the conference room slots.</summary>
public sealed class Reservation : Entity
{
    public const int NotesMaxLength = 500;
    public const int CancellationReasonMaxLength = 250;

    private Reservation()
    {
    }

    private Reservation(Investor investor, Presenter presenter, RoomSlot slot, int sectorId, string? notes, DateTime createdAtUtc)
    {
        Investor = investor;
        Presenter = presenter;
        RoomSlot = slot;
        SectorId = sectorId;
        Notes = Text.Optional(notes, "Notes", NotesMaxLength);
        CreatedAtUtc = createdAtUtc;
        Status = ReservationStatus.Confirmed;
    }

    public int InvestorId { get; private set; }

    public Investor Investor { get; private set; } = null!;

    public int PresenterId { get; private set; }

    public Presenter Presenter { get; private set; } = null!;

    public int RoomSlotId { get; private set; }

    public RoomSlot RoomSlot { get; private set; } = null!;

    public int SectorId { get; private set; }

    public Sector Sector { get; private set; } = null!;

    public ReservationStatus Status { get; private set; }

    public string? Notes { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? CancelledAtUtc { get; private set; }

    public string? CancellationReason { get; private set; }

    /// <summary>How the meeting went. Every meeting starts out <see cref="MeetingOutcome.Scheduled"/>.</summary>
    public MeetingOutcome Outcome { get; private set; }

    /// <summary>When the outcome was last set, or <see langword="null"/> while the meeting is still just scheduled.</summary>
    public DateTime? OutcomeRecordedAtUtc { get; private set; }

    /// <summary>Books the meeting.</summary>
    /// <remarks>
    /// The scheduling rules involve several aggregates, so the booking code checks them with
    /// <see cref="Scheduling.MeetingRules"/> before it gets here. Confirming also renews both participants' concurrency
    /// stamps, and the database only allows one confirmed reservation per slot, so a racing booking can't sneak in.
    /// </remarks>
    public static Reservation Confirm(Investor investor, Presenter presenter, RoomSlot slot, int sectorId, string? notes, DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(investor);
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(slot);

        investor.RenewConcurrencyStamp();
        presenter.RenewConcurrencyStamp();
        return new Reservation(investor, presenter, slot, sectorId, notes, createdAtUtc);
    }

    /// <summary>Calls the meeting off. The room slot and both people are free again for that hour.</summary>
    public void Cancel(string? reason, DateTime cancelledAtUtc)
    {
        if (Status == ReservationStatus.Cancelled)
        {
            throw new DomainException("This reservation is already cancelled.");
        }

        if (Outcome.IsHeld())
        {
            throw new DomainException(
                "This meeting has already taken place, so it can't be cancelled. If it was checked in by mistake, set it back to Scheduled first.");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc;
        CancellationReason = Text.Optional(reason, "Cancellation reason", CancellationReasonMaxLength);
    }

    /// <summary>
    /// Moves the meeting to another room slot, at another time or in another room. Who's meeting and what about stay
    /// the same: changing those means cancelling and booking a new meeting.
    /// </summary>
    /// <remarks>
    /// As with <see cref="Confirm"/>, the booking code checks the scheduling rules first. Moving renews both
    /// participants' concurrency stamps, so it can't race a booking for either of them.
    /// </remarks>
    public void MoveTo(RoomSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (Status == ReservationStatus.Cancelled)
        {
            throw new DomainException("This meeting was cancelled, so it can't be moved. Book a new one instead.");
        }

        if (Outcome.IsHeld())
        {
            throw new DomainException(
                "This meeting has already taken place, so it can't be moved. If it was checked in by mistake, set it back to Scheduled first.");
        }

        Investor.RenewConcurrencyStamp();
        Presenter.RenewConcurrencyStamp();
        RoomSlot = slot;
        RoomSlotId = slot.Id;
    }

    /// <summary>Replaces the notes on the meeting. Blank notes clear them.</summary>
    public void UpdateNotes(string? notes) => Notes = Text.Optional(notes, "Notes", NotesMaxLength);

    /// <summary>
    /// Records how the meeting went: checked in, then a deal, a follow-up or no match. Organizers can correct it in any
    /// direction, including back to <see cref="MeetingOutcome.Scheduled"/>, since mistakes happen on a busy day.
    /// </summary>
    public void RecordOutcome(MeetingOutcome outcome, DateTime recordedAtUtc)
    {
        if (!Enum.IsDefined(outcome))
        {
            throw new DomainException("That isn't a meeting outcome.");
        }

        if (Status == ReservationStatus.Cancelled)
        {
            throw new DomainException("This meeting was cancelled, so there's no outcome to record.");
        }

        Outcome = outcome;
        OutcomeRecordedAtUtc = outcome.IsHeld() ? recordedAtUtc : null;
    }
}
