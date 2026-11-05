using Ems.Domain.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    private static readonly string Confirmed = $"'{nameof(ReservationStatus.Confirmed)}'";

    private static readonly string AllStatuses = string.Join(", ", Enum.GetNames<ReservationStatus>().Select(name => $"'{name}'"));

    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations", table => table.HasCheckConstraint("CK_Reservations_Status", $"[Status] IN ({AllStatuses})"));

        builder.Property(reservation => reservation.Notes).HasMaxLength(Reservation.NotesMaxLength);
        builder.Property(reservation => reservation.CancellationReason).HasMaxLength(Reservation.CancellationReasonMaxLength);

        // History is never deleted implicitly: removing a slot, participant or sector that still has reservations fails.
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

        // The database's own guarantee against double booking: a slot carries at most one confirmed reservation.
        builder.HasIndex(reservation => reservation.RoomSlotId)
            .IsUnique()
            .HasFilter($"[Status] = {Confirmed}")
            .HasDatabaseName("UX_Reservations_ConfirmedSlot");

        builder.HasIndex(reservation => new { reservation.InvestorId, reservation.Status });
        builder.HasIndex(reservation => new { reservation.PresenterId, reservation.Status });
    }
}
