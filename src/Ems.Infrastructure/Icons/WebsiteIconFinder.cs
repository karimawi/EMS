using System.Net;
using System.Text;
using Ems.Application.Abstractions;
using Ems.Domain.Organizations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ems.Infrastructure.Icons;

/// <summary>
/// Finds a company's icon and makes it a square picture of up to 800 pixels, the way logo.dev serves logos. It asks,
/// in order: logo.dev, when there's a key for it; the company's own website, the way a browser would (the icons the
/// home page links to, the ones in its web app manifest, <c>/apple-touch-icon.png</c> and <c>/favicon.ico</c>); and
/// then Google's and DuckDuckGo's public favicon services, which know the icons of sites that turn robots away, like
/// cibeg.com behind its bot check. It keeps the sharpest picture it actually gets, not the one a page claims is.
/// </summary>
/// <remarks>
/// It's careful, because the address comes from a form. Every address we request has to be a public one (and
/// <see cref="PublicNetwork"/> checks the connections too), we follow redirects ourselves so each hop gets checked,
/// downloads are capped, pictures are decoded with a size limit, and the whole search has a time limit. Results are
/// remembered for a while, so the preview in the editor and the save right after it only go out once.
/// </remarks>
internal sealed partial class WebsiteIconFinder(
    HttpClient http,
    IMemoryCache cache,
    IIconImageProcessor processor,
    IOptions<IconOptions> options,
    ILogger<WebsiteIconFinder> logger) : IWebsiteIconFinder
{
    // The <head> is near the top, so a megabyte of page is more than enough to find the icon links.
    private const int MaxPageBytes = 1024 * 1024;
    private const int MaxManifestBytes = 64 * 1024;
    private const int MaxRedirects = 5;
    private const int MaxDownloads = 4;

    // From this size on an icon is sharp everywhere we show it, so there's no need to keep looking.
    private const int SharpEnough = 256;

    // A site's own icon smaller than this is worth comparing with what Google has for it.
    private const int WorthComparing = 128;

    private static readonly TimeSpan SearchBudget = TimeSpan.FromSeconds(20);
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
        // logo.dev's logos are picked by people and already the right shape, so when it has one, that's the one.
        if (LogoDev(website) is ({ } request, { } credit) && await TryIconAsync(request, credit, cancellationToken) is { } logo)
        {
            return logo.Found;
        }

        var (best, pageUrl) = await FromWebsiteAsync(website, cancellationToken);

        if (best is null || best.Size < WorthComparing)
        {
            best = Sharper(best, await TryIconAsync(GoogleFavicon(pageUrl), credit: null, cancellationToken));
        }

        best ??= await TryIconAsync(DuckDuckGoFavicon(pageUrl), credit: null, cancellationToken);

        if (best is null)
        {
            LogNoIcon(logger, website);
        }

        return best?.Found;
    }

    /// <summary>The sharpest of the best few icons the site points at, and the page we ended up reading.</summary>
    private async Task<(Candidate? Best, Uri PageUrl)> FromWebsiteAsync(Uri website, CancellationToken cancellationToken)
    {
        var page = await TryDownloadAsync(website, MaxPageBytes, cutShort: true, cancellationToken);
        if (page is null && WithWww(website) is { } www)
        {
            // People type "cibeg.com" for a site that only answers at www.cibeg.com, so give that one go.
            page = await TryDownloadAsync(www, MaxPageBytes, cutShort: true, cancellationToken);
        }

        var pageUrl = page?.Url ?? website;

        var links = new List<IconLink>();
        if (page is not null && IsHtml(page.MediaType))
        {
            var (icons, manifestUrl) = IconLinks.FromHtml(Encoding.UTF8.GetString(page.Content), pageUrl);
            links.AddRange(icons);
            if (manifestUrl is not null
                && await TryDownloadAsync(manifestUrl, MaxManifestBytes, cutShort: false, cancellationToken) is { } manifest)
            {
                links.AddRange(IconLinks.FromManifest(manifest.Content, manifest.Url));
            }
        }

        links.Add(IconLinks.DefaultAppleTouchIcon(pageUrl));
        links.Add(IconLinks.DefaultFavicon(pageUrl));

        // Pages often claim a bigger icon than they serve, so measure what actually arrives.
        Candidate? best = null;
        foreach (var link in IconLinks.Rank(links).Take(MaxDownloads))
        {
            // Some pages inline their favicon as a data: URL. There's nothing to download, and the page gets the credit.
            var credit = link.Url.Scheme == "data" ? pageUrl : null;
            best = Sharper(best, await TryIconAsync(link.Url, credit, cancellationToken));
            if (best?.Size >= SharpEnough)
            {
                break;
            }
        }

        return (best, pageUrl);
    }

    /// <summary>Downloads a picture and squares it, or <see langword="null"/> if it isn't one we can use.</summary>
    /// <param name="url">Where to get it: a web address or a data: URL.</param>
    /// <param name="credit">What to say it came from, when that isn't simply where we downloaded it.</param>
    /// <param name="cancellationToken">Stops the download.</param>
    private async Task<Candidate?> TryIconAsync(Uri url, Uri? credit, CancellationToken cancellationToken)
    {
        byte[]? content;
        Uri? source;
        if (url.Scheme == "data")
        {
            content = DecodeDataUrl(url);
            source = credit;
        }
        else
        {
            var download = await TryDownloadAsync(url, CompanyIcon.MaxSourceBytes, cutShort: false, cancellationToken);
            content = download?.Content;
            source = credit ?? download?.Url;
        }

        return content is not null
            && source is not null
            && source.AbsoluteUri.Length <= CompanyIcon.SourceUrlMaxLength
            && processor.MakeSquare(content) is { } square
                ? new Candidate(new FoundIcon(square.Content, source), square.Size)
                : null;
    }

    // The earlier one wins a tie: it came from a source we trust more.
    private static Candidate? Sharper(Candidate? first, Candidate? second) =>
        second is not null && (first is null || second.Size > first.Size) ? second : first;

    /// <summary>
    /// logo.dev's address for the site's domain, asking for the largest square PNG and a 404 when it has no logo, and
    /// the address to credit, which leaves the key out because it's shown in the editor and saved with the icon.
    /// </summary>
    private (Uri Request, Uri Credit)? LogoDev(Uri website)
    {
        if (options.Value.LogoDevToken is not { Length: > 0 } token)
        {
            return null;
        }

        var domain = website.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? website.Host[4..] : website.Host;
        var credit = new Uri($"https://img.logo.dev/{Uri.EscapeDataString(domain)}");
        var request = new Uri(
            $"{credit.AbsoluteUri}?token={Uri.EscapeDataString(token)}&size={CompanyIcon.MaxPixels}&format=png&fallback=404");
        return (request, credit);
    }

    // The service Chrome itself uses for favicons. It answers 404 when it doesn't know the site.
    private static Uri GoogleFavicon(Uri pageUrl) => new(
        "https://t1.gstatic.com/faviconV2?client=SOCIAL&type=FAVICON&fallback_opts=TYPE,SIZE,URL&size=256&url="
        + Uri.EscapeDataString(pageUrl.GetLeftPart(UriPartial.Authority)));

    private static Uri DuckDuckGoFavicon(Uri pageUrl) => new($"https://icons.duckduckgo.com/ip3/{pageUrl.Host}.ico");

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

    private sealed record Candidate(FoundIcon Found, int Size);
}
