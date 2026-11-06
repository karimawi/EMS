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

        Status = ReservationStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc;
        CancellationReason = Text.Optional(reason, "Cancellation reason", CancellationReasonMaxLength);
    }
}
