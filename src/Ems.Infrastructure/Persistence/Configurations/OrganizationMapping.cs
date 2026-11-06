using Ems.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

internal static class OrganizationMapping
{
    /// <summary>
    /// Maps the website and icon columns every organization has. Icons live in a table of their own, so loading a
    /// hotel or a participant never drags the images along. It just points at them, and the cleanup deletes the ones
    /// nobody points at any more.
    /// </summary>
    public static void MapWebsiteAndIcons<TOrganization>(this EntityTypeBuilder<TOrganization> builder)
        where TOrganization : Organization
    {
        builder.Property(organization => organization.Website).HasMaxLength(WebAddress.MaxLength);
        builder.Ignore(organization => organization.IconId);
        builder.HasOne<CompanyIcon>().WithMany().HasForeignKey(organization => organization.DetectedIconId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CompanyIcon>().WithMany().HasForeignKey(organization => organization.CustomIconId).OnDelete(DeleteBehavior.Restrict);
    }
}
