using System.Net;
using System.Text;
using Ems.Application.Abstractions;
using Ems.Domain.Organizations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Ems.Infrastructure.Icons;

/// <summary>
/// Finds a company's icon the way a browser would: the icons its home page links to, the ones in its web app
/// manifest, and finally <c>/favicon.ico</c>. It tries the best few until one turns out to be an image we can use.
/// </summary>
/// <remarks>
/// It's careful, because the address comes from a form. Every address we request has to be a public one (and
/// <see cref="PublicNetwork"/> checks the connections too), we follow redirects ourselves so each hop gets checked,
/// downloads are capped, and the whole search has a time limit. Results are remembered for a while, so the preview in
/// the editor and the save right after it only go to the site once.
/// </remarks>
internal sealed partial class WebsiteIconFinder(HttpClient http, IMemoryCache cache, ILogger<WebsiteIconFinder> logger)
    : IWebsiteIconFinder
{
    // The <head> is near the top, so a megabyte of page is more than enough to find the icon links.
    private const int MaxPageBytes = 1024 * 1024;
    private const int MaxManifestBytes = 64 * 1024;
    private const int MaxRedirects = 5;
    private const int MaxDownloads = 4;

    private static readonly TimeSpan SearchBudget = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RememberFor = TimeSpan.FromMinutes(30);

    public async Task<FoundIcon?> FindAsync(Uri website, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(website);
        var key = (nameof(WebsiteIconFinder), website.AbsoluteUri);
        if (cache.TryGetValue(key, out FoundIcon? remembered))
        {
            return remembered;
        }

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(SearchBudget);
        FoundIcon? icon;
        try
        {
            icon = await SearchAsync(website, budget.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogOutOfTime(logger, website, SearchBudget.TotalSeconds);
            icon = null;
        }

        // Remember misses too, so a site without an icon doesn't get asked again on every save.
        cache.Set(key, icon, RememberFor);
        return icon;
    }

    private async Task<FoundIcon?> SearchAsync(Uri website, CancellationToken cancellationToken)
    {
        var page = await TryDownloadAsync(website, MaxPageBytes, cutShort: true, cancellationToken);
        if (page is null && WithWww(website) is { } www)
        {
            // People type "cibeg.com" for a site that only answers at www.cibeg.com, so give that one go.
            page = await TryDownloadAsync(www, MaxPageBytes, cutShort: true, cancellationToken);
        }

        var pageUrl = page?.Url ?? website;

        var candidates = new List<IconLink>();
        if (page is not null && IsHtml(page.MediaType))
        {
            var (icons, manifestUrl) = IconLinks.FromHtml(Encoding.UTF8.GetString(page.Content), pageUrl);
            candidates.AddRange(icons);
            if (manifestUrl is not null
                && await TryDownloadAsync(manifestUrl, MaxManifestBytes, cutShort: false, cancellationToken) is { } manifest)
            {
                candidates.AddRange(IconLinks.FromManifest(manifest.Content, manifest.Url));
            }
        }

        candidates.Add(IconLinks.DefaultFavicon(pageUrl));

        foreach (var candidate in IconLinks.Rank(candidates).Take(MaxDownloads))
        {
            if (await TryFetchIconAsync(candidate.Url, pageUrl, cancellationToken) is { } icon)
            {
                return icon;
            }
        }

        LogNoIcon(logger, website);
        return null;
    }

    private async Task<FoundIcon?> TryFetchIconAsync(Uri url, Uri pageUrl, CancellationToken cancellationToken)
    {
        FoundIcon? icon;
        if (url.Scheme == "data")
        {
            // Some pages inline their favicon as a data: URL. There's nothing to download, and the page gets the credit.
            icon = DecodeDataUrl(url) is { } inline ? new FoundIcon(inline, pageUrl) : null;
        }
        else
        {
            var download = await TryDownloadAsync(url, CompanyIcon.MaxBytes, cutShort: false, cancellationToken);
            icon = download is null ? null : new FoundIcon(download.Content, download.Url);
        }

        return icon is not null
            && icon.Content.Length <= CompanyIcon.MaxBytes
            && ImageFormat.Detect(icon.Content) is not null
            && icon.Source.AbsoluteUri.Length <= CompanyIcon.SourceUrlMaxLength
                ? icon
                : null;
    }

    /// <summary>
    /// Fetches an address, following up to five redirects by hand so every hop gets checked before we go there. With
    /// <paramref name="cutShort"/> a body over <paramref name="maxBytes"/> is cut off; otherwise it counts as a miss.
    /// </summary>
    private async Task<Download?> TryDownloadAsync(Uri url, int maxBytes, bool cutShort, CancellationToken cancellationToken)
    {
        try
        {
            for (var redirects = 0; redirects <= MaxRedirects; redirects++)
            {
                if (!WebAddress.IsPublicWebAddress(url))
                {
                    return null;
                }

                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (IsRedirect(response.StatusCode) && response.Headers.Location is { } location)
                {
                    url = new Uri(url, location);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var content = await ReadAsync(response.Content, maxBytes, cutShort, cancellationToken);
                return content is null ? null : new Download(url, response.Content.Headers.ContentType?.MediaType, content);
            }

            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            LogDownloadFailed(logger, url, exception.Message);
            return null;
        }
    }

    private static async Task<byte[]?> ReadAsync(HttpContent content, int maxBytes, bool cutShort, CancellationToken cancellationToken)
    {
        if (!cutShort && content.Headers.ContentLength > maxBytes)
        {
            return null;
        }

        // Read one byte past the limit, which is how we can tell the body was too big. The server's Content-Length
        // can't be trusted for that, and compressed responses don't have one anyway.
        var buffer = new byte[maxBytes + 1];
        var length = 0;
        await using (var stream = await content.ReadAsStreamAsync(cancellationToken))
        {
            int read;
            while (length < buffer.Length && (read = await stream.ReadAsync(buffer.AsMemory(length), cancellationToken)) > 0)
            {
                length += read;
            }
        }

        if (length > maxBytes)
        {
            if (!cutShort)
            {
                return null;
            }

            length = maxBytes;
        }

        return buffer[..length];
    }

    // data:[<media type>][;base64],<data>
    private static byte[]? DecodeDataUrl(Uri url)
    {
        var text = url.OriginalString;
        var comma = text.IndexOf(',', StringComparison.Ordinal);
        if (!text.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || comma < 0)
        {
            return null;
        }

        var data = Uri.UnescapeDataString(text[(comma + 1)..]);
        try
        {
            return text[..comma].EndsWith(";base64", StringComparison.OrdinalIgnoreCase)
                ? Convert.FromBase64String(data)
                : Encoding.UTF8.GetBytes(data);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static Uri? WithWww(Uri website) =>
        website.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            ? null
            : new UriBuilder(website) { Host = "www." + website.Host }.Uri;

    // No Content-Type at all is common enough on old sites that we give the page the benefit of the doubt.
    private static bool IsHtml(string? mediaType) =>
        mediaType is null or "text/html" or "application/xhtml+xml";

    private static bool IsRedirect(HttpStatusCode status) => status is
        HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther
        or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;

    [LoggerMessage(Level = LogLevel.Information, Message = "Couldn't download {Url}: {Reason}")]
    private static partial void LogDownloadFailed(ILogger logger, Uri url, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "No usable icon on {Website}")]
    private static partial void LogNoIcon(ILogger logger, Uri website);

    [LoggerMessage(Level = LogLevel.Information, Message = "Gave up looking for an icon on {Website} after {Seconds} seconds")]
    private static partial void LogOutOfTime(ILogger logger, Uri website, double seconds);

    private sealed record Download(Uri Url, string? MediaType, byte[] Content);
}
