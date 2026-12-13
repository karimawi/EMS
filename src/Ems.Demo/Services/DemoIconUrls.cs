using System.Collections.Concurrent;
using Ems.Application.Organizations;
using Ems.Infrastructure.Persistence;
using Ems.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Ems.Demo.Services;

/// <summary>
/// The server app serves saved icons from its own address. The demo has no server, so an icon is either the favicon
/// address it was found at (see <see cref="DemoIconFinder"/>) or the picture itself, written into the page.
/// </summary>
public sealed class DemoIconUrls(IDbContextFactory<EmsDbContext> dbFactory) : IIconUrls
{
    // A saved icon never changes, so each one is only looked up once.
    private readonly ConcurrentDictionary<Guid, string> _known = new();

    public string UrlOf(Guid iconId)
    {
        if (_known.TryGetValue(iconId, out var known))
        {
            return known;
        }

        // The database is in this page's memory, so a lookup is as quick as a dictionary's.
        using var db = dbFactory.CreateDbContext();
        var icon = db.CompanyIcons
            .Where(candidate => candidate.Id == iconId)
            .Select(candidate => new { candidate.SourceUrl, candidate.Content, candidate.ContentType })
            .SingleOrDefault();
        if (icon is null)
        {
            return string.Empty;
        }

        var url = DemoIconFinder.IsFavicon(icon.SourceUrl)
            ? icon.SourceUrl!
            : new IconImage(icon.Content, icon.ContentType).ToDataUrl();
        _known[iconId] = url;
        return url;
    }

    public string PreviewOf(DetectedIcon found)
    {
        ArgumentNullException.ThrowIfNull(found);
        return DemoIconFinder.IsFavicon(found.Source.AbsoluteUri) ? found.Source.AbsoluteUri : found.Image.ToDataUrl();
    }
}
