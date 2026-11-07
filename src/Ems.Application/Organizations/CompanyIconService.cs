using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Organizations;

/// <summary>Company icons: finding them on websites, checking uploads and handing out saved ones.</summary>
public interface ICompanyIconService
{
    /// <summary>Looks for an icon on the website so the editor can preview it. Nothing gets saved.</summary>
    Task<DetectedIcon?> DetectAsync(Uri website, CancellationToken cancellationToken = default);

    /// <summary>Checks an uploaded file is an image we can use, and squares it the way found icons are.</summary>
    Result<IconImage> CheckUpload(byte[] content);

    /// <summary>A saved icon, or <see langword="null"/> if there's no icon with that id.</summary>
    Task<IconImage?> GetAsync(Guid iconId, CancellationToken cancellationToken = default);
}

internal sealed class CompanyIconService(
    IEmsDbContextFactory dbFactory, IWebsiteIconFinder finder, IIconImageProcessor processor, TimeProvider clock) : ICompanyIconService
{
    public async Task<DetectedIcon?> DetectAsync(Uri website, CancellationToken cancellationToken = default)
    {
        if (await finder.FindAsync(website, cancellationToken) is not { } found)
        {
            return null;
        }

        // Put it through the same checks a saved icon gets, so the preview never shows something we'd refuse to keep.
        var icon = UnitOfWork.Apply(() => CompanyIcon.Create(found.Content, found.Source, Now));
        return icon.IsSuccess
            ? new DetectedIcon(new IconImage(icon.Value.Content, icon.Value.ContentType), found.Source)
            : null;
    }

    public Result<IconImage> CheckUpload(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length > CompanyIcon.MaxSourceBytes)
        {
            return Error.Validation($"Icons can be up to {CompanyIcon.MaxSourceBytes / 1024 / 1024} MB, and this one is {Math.Ceiling(content.Length / 1024.0 / 1024.0)} MB.");
        }

        if (processor.MakeSquare(content) is not { } square)
        {
            return Error.Validation("That isn't a PNG, JPEG, GIF, WebP, BMP, ICO or SVG picture we can read.");
        }

        var icon = UnitOfWork.Apply(() => CompanyIcon.Create(square.Content, source: null, Now));
        return icon.IsSuccess ? new IconImage(icon.Value.Content, icon.Value.ContentType) : icon.Error;
    }

    public async Task<IconImage?> GetAsync(Guid iconId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.CompanyIcons
            .Where(icon => icon.Id == iconId)
            .Select(icon => new IconImage(icon.Content, icon.ContentType))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;
}
