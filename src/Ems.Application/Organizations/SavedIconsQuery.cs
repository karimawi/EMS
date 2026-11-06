using Ems.Application.Abstractions;
using Ems.Domain.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Organizations;

internal static class SavedIconsQuery
{
    /// <summary>What an editor needs to know about an organization's icons. Only the detected icon's address is looked up.</summary>
    public static async Task<SavedIcons> LoadAsync(IEmsDbContext db, Organization organization, CancellationToken cancellationToken)
    {
        var detectedSource = organization.DetectedIconId is { } detectedId
            ? await db.CompanyIcons.Where(icon => icon.Id == detectedId).Select(icon => icon.SourceUrl).SingleOrDefaultAsync(cancellationToken)
            : null;
        return new SavedIcons(organization.Website, organization.DetectedIconId, detectedSource, organization.CustomIconId);
    }
}
