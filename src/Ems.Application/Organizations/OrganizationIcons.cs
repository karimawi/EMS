using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Organizations;

namespace Ems.Application.Organizations;

/// <summary>Applies a form's icon choices to a hotel or participant before it's saved.</summary>
internal static class OrganizationIcons
{
    /// <summary>
    /// First whatever the user did (uploaded their own icon, or hit Reset), then a look at their website if we don't
    /// have an icon for the address they have now. A website without a usable icon just means no icon, never an error.
    /// </summary>
    public static async Task<Result> ApplyAsync(
        IEmsDbContext db,
        Organization organization,
        IIconForm form,
        IWebsiteIconFinder finder,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (form.UseDetectedIcon)
        {
            organization.ResetIcon();
        }
        else if (form.UploadedIcon is { } upload)
        {
            var custom = UnitOfWork.Apply(() => CompanyIcon.Create(upload.Content, source: null, now));
            if (!custom.IsSuccess)
            {
                return custom.Error;
            }

            db.CompanyIcons.Add(custom.Value);
            organization.UseCustomIcon(custom.Value);
        }

        if (organization.Website is { } website
            && organization.DetectedIconId is null
            && await finder.FindAsync(new Uri(website), cancellationToken) is { } found)
        {
            var detected = UnitOfWork.Apply(() => CompanyIcon.Create(found.Content, found.Source, now));
            if (detected.IsSuccess)
            {
                db.CompanyIcons.Add(detected.Value);
                organization.UseDetectedIcon(detected.Value);
            }
        }

        return Result.Success();
    }
}
