using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Participants;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Participants;

/// <summary>An icon ready to show: the bytes and their media type.</summary>
public sealed record IconImage(byte[] Content, string ContentType)
{
    /// <summary>The image as a data: URL, which is handy for a preview before anything is saved.</summary>
    public string ToDataUrl() => $"data:{ContentType};base64,{Convert.ToBase64String(Content)}";
}

/// <summary>An icon we found on a website that hasn't been saved anywhere yet.</summary>
public sealed record DetectedIcon(IconImage Image, Uri Source);

/// <summary>Company icons: finding them on websites, checking uploads and handing out saved ones.</summary>
public interface ICompanyIconService
{
    /// <summary>Looks for an icon on the website so the editor can preview it. Nothing gets saved.</summary>
    Task<DetectedIcon?> DetectAsync(Uri website, CancellationToken cancellationToken = default);

    /// <summary>Checks an uploaded file is an image we can use as an icon.</summary>
    Result<IconImage> CheckUpload(byte[] content);

    /// <summary>A saved icon, or <see langword="null"/> if there's no icon with that id.</summary>
    Task<IconImage?> GetAsync(Guid iconId, CancellationToken cancellationToken = default);
}

internal sealed class CompanyIconService(IEmsDbContextFactory dbFactory, IWebsiteIconFinder finder, TimeProvider clock)
    : ICompanyIconService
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
        var icon = UnitOfWork.Apply(() => CompanyIcon.Create(content, source: null, Now));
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
