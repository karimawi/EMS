using Ems.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    private static readonly string Confirmed = $"'{nameof(ReservationStatus.Confirmed)}'";

    private static readonly string AllStatuses = string.Join(", ", Enum.GetNames<ReservationStatus>().Select(name => $"'{name}'"));

    private static readonly string AllOutcomes = string.Join(", ", Enum.GetNames<MeetingOutcome>().Select(name => $"'{name}'"));

    private static readonly string Scheduled = $"'{nameof(MeetingOutcome.Scheduled)}'";

    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", table =>
        {
            table.HasCheckConstraint("CK_Reservations_Status", $"[Status] IN ({AllStatuses})");
            table.HasCheckConstraint("CK_Reservations_Outcome", $"[Outcome] IN ({AllOutcomes})");

            // A cancelled meeting never took place, so it can't have an outcome.
            table.HasCheckConstraint("CK_Reservations_CancelledOutcome", $"[Status] = {Confirmed} OR [Outcome] = {Scheduled}");
        });

        builder.Property(reservation => reservation.Notes).HasMaxLength(Reservation.NotesMaxLength);
        builder.Property(reservation => reservation.CancellationReason).HasMaxLength(Reservation.CancellationReasonMaxLength);

        // Never delete history behind anyone's back. Removing a slot, participant or sector that still has reservations fails.
        builder.HasOne(reservation => reservation.RoomSlot)
            .WithMany(slot => slot.Reservations)
            .HasForeignKey(reservation => reservation.RoomSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(reservation => reservation.Investor)
            .WithMany(investor => investor.Reservations)
            .HasForeignKey(reservation => reservation.InvestorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(reservation => reservation.Presenter)
            .WithMany(presenter => presenter.Reservations)
            .HasForeignKey(reservation => reservation.PresenterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(reservation => reservation.Sector)
            .WithMany()
            .HasForeignKey(reservation => reservation.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        // The database's own guard against double booking: one confirmed reservation per slot, at most.
        builder.HasIndex(reservation => reservation.RoomSlotId)
            .IsUnique()
            .HasFilter($"[Status] = {Confirmed}")
            .HasDatabaseName("UX_Reservations_ConfirmedSlot");

        builder.HasIndex(reservation => new { reservation.InvestorId, reservation.Status });
        builder.HasIndex(reservation => new { reservation.PresenterId, reservation.Status });
    }
}
