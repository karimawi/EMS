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

        // The domain catches overlaps. This index stops exact duplicates even if two people add the same slot at once.
        builder.HasIndex(slot => new { slot.ConferenceRoomId, slot.Date, slot.StartTime }).IsUnique();

        // Every day's schedule, board and report starts from the slots of that day.
        builder.HasIndex(slot => new { slot.Date, slot.StartTime });
    }
}
