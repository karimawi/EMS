using Ems.Domain.Hotels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class RoomSlotConfiguration : IEntityTypeConfiguration<RoomSlot>
{
    public void Configure(EntityTypeBuilder<RoomSlot> builder)
    {
        builder.ToTable("RoomSlots", table => table.HasCheckConstraint("CK_RoomSlots_TimeRange", "[StartTime] < [EndTime]"));

        builder.Ignore(slot => slot.Time);

        // Overlaps are a domain rule; the index stops exact duplicates even if two editors race.
        builder.HasIndex(slot => new { slot.ConferenceRoomId, slot.StartTime }).IsUnique();
    }
}
