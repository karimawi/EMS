using Ems.Domain.Hotels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class ConferenceRoomConfiguration : IEntityTypeConfiguration<ConferenceRoom>
{
    public void Configure(EntityTypeBuilder<ConferenceRoom> builder)
    {
        builder.ToTable("ConferenceRooms", table => table.HasCheckConstraint(
            "CK_ConferenceRooms_Capacity",
            $"[Capacity] BETWEEN {ConferenceRoom.MinCapacity} AND {ConferenceRoom.MaxCapacity}"));

        builder.Property(room => room.Name).HasMaxLength(ConferenceRoom.NameMaxLength);

        builder.HasIndex(room => new { room.HotelId, room.Name }).IsUnique();

        builder.HasMany(room => room.Slots)
            .WithOne(slot => slot.ConferenceRoom)
            .HasForeignKey(slot => slot.ConferenceRoomId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
