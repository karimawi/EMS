using Ems.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal sealed class CompanyIconConfiguration : IEntityTypeConfiguration<CompanyIcon>
{
    public void Configure(EntityTypeBuilder<CompanyIcon> builder)
    {
        builder.ToTable("CompanyIcons");

        // The domain makes the ids (version 7 GUIDs, which sort by time), so the database never has to.
        builder.Property(icon => icon.Id).ValueGeneratedNever();
        builder.Property(icon => icon.Content).HasMaxLength(CompanyIcon.MaxBytes);
        builder.Property(icon => icon.ContentType).HasMaxLength(CompanyIcon.ContentTypeMaxLength).IsUnicode(false);
        builder.Property(icon => icon.SourceUrl).HasMaxLength(CompanyIcon.SourceUrlMaxLength);
    }
}
