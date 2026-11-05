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

        // Reference data ships with the schema, so SSIS, SSRS and the app all start from the same catalog.
        builder.HasData(SectorCatalog.Defaults.Select((name, index) => new { Id = index + 1, Name = name }));
    }
}
