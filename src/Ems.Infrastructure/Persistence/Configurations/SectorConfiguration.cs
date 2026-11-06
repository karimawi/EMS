using Ems.Domain.Sectors;
using Ems.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class SectorConfiguration : IEntityTypeConfiguration<Sector>
{
    public void Configure(EntityTypeBuilder<Sector> builder)
    {
        builder.ToTable("Sectors");

        builder.Property(sector => sector.Name).HasMaxLength(Sector.NameMaxLength);

        builder.HasIndex(sector => sector.Name).IsUnique();

        // The starter sectors ship with the schema, so SSIS, SSRS and the app all begin with the same list.
        builder.HasData(SectorCatalog.Defaults.Select((sector, index) => new { Id = index + 1, sector.Name, sector.Icon }));
    }
}
