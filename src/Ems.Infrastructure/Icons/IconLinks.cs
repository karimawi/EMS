using System.Globalization;
using System.Text.Json;
using AngleSharp.Html.Parser;

namespace Ems.Infrastructure.Icons;

/// <summary>Where we heard about an icon. It tells us roughly how big the icon is when the site doesn't say.</summary>
internal enum IconSource
{
    /// <summary>A plain <c>&lt;link rel="icon"&gt;</c>, usually a small favicon.</summary>
    Favicon,

    /// <summary>An <c>apple-touch-icon</c>, made to look good on a phone's home screen.</summary>
    AppleTouchIcon,

    /// <summary>An icon listed in the site's web app manifest.</summary>
    Manifest,

    /// <summary><c>/favicon.ico</c>, which browsers try when a page doesn't mention an icon at all.</summary>
    DefaultFavicon,
}

/// <summary>An icon a site points at, with whatever it told us about its size and type.</summary>
internal sealed record IconLink(Uri Url, IconSource Source, int? Size = null, string? MediaType = null)
{
    public bool IsSvg =>
        string.Equals(MediaType, "image/svg+xml", StringComparison.OrdinalIgnoreCase)
        || Url.AbsolutePath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
        || Url.AbsoluteUri.StartsWith("data:image/svg+xml", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Finds the icons a site points at and ranks them, best first. There's no network in here, only parsing.</summary>
internal static class IconLinks
{
    // From this size on an icon is plenty sharp for us, so anything bigger doesn't earn extra points.
    private const int SharpEnough = 512;

    /// <summary>The icons a page links to, plus its web app manifest if it has one.</summary>
    public static (IReadOnlyList<IconLink> Icons, Uri? Manifest) FromHtml(string html, Uri pageUrl)
    {
        var document = new HtmlParser().ParseDocument(html);
        var baseUrl = Resolve(pageUrl, document.QuerySelector("base[href]")?.GetAttribute("href")) ?? pageUrl;

        var icons = new List<IconLink>();
        Uri? manifest = null;
        foreach (var link in document.QuerySelectorAll("link[rel][href]"))
        {
            if (Resolve(baseUrl, link.GetAttribute("href")) is not { } url)
            {
                continue;
            }

            var rel = (link.GetAttribute("rel") ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (Has(rel, "manifest"))
            {
                manifest ??= url;
            }
            else if (Has(rel, "apple-touch-icon") || Has(rel, "apple-touch-icon-precomposed"))
            {
                icons.Add(new IconLink(url, IconSource.AppleTouchIcon, LargestSize(link.GetAttribute("sizes")), link.GetAttribute("type")));
            }
            else if (Has(rel, "icon"))
            {
                // That leaves out "mask-icon", which is a one-colour silhouette for Safari's pinned tabs.
                icons.Add(new IconLink(url, IconSource.Favicon, LargestSize(link.GetAttribute("sizes")), link.GetAttribute("type")));
            }
        }

        return (icons, manifest);
    }

    /// <summary>The icons in a web app manifest, minus the one-colour "monochrome" ones.</summary>
    public static IReadOnlyList<IconLink> FromManifest(byte[] json, Uri manifestUrl)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("icons", out var entries)
                || entries.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var icons = new List<IconLink>();
            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object || Resolve(manifestUrl, Text(entry, "src")) is not { } url)
                {
                    continue;
                }

                var purposes = (Text(entry, "purpose") ?? "any").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (purposes.Length > 0 && purposes.All(purpose => purpose.Equals("monochrome", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                icons.Add(new IconLink(url, IconSource.Manifest, LargestSize(Text(entry, "sizes")), Text(entry, "type")));
            }

            return icons;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Where browsers look when a page doesn't link to an icon at all.</summary>
    public static IconLink DefaultFavicon(Uri pageUrl) => new(new Uri(pageUrl, "/favicon.ico"), IconSource.DefaultFavicon);

    /// <summary>Where iPhones look for a home-screen icon, which many sites serve without linking to it.</summary>
    public static IconLink DefaultAppleTouchIcon(Uri pageUrl) =>
        new(new Uri(pageUrl, "/apple-touch-icon.png"), IconSource.AppleTouchIcon, 180);

    /// <summary>
    /// The links, best first, with duplicates dropped. Scalable SVG wins, then the biggest picture up to 512 pixels.
    /// When a site doesn't give a size, an apple-touch-icon is usually 180 pixels and a plain favicon 32.
    /// </summary>
    public static IEnumerable<IconLink> Rank(IEnumerable<IconLink> links) =>
        links.DistinctBy(link => link.Url.AbsoluteUri).OrderByDescending(Score);

    private static int Score(IconLink link) => link.IsSvg
        ? int.MaxValue
        : Math.Min(SharpEnough, link.Size ?? link.Source switch
        {
            IconSource.AppleTouchIcon => 180,
            IconSource.DefaultFavicon => 16,
            _ => 32,
        });

    // "16x16 32x32" means 32 and "any" means it scales, which is as good as it gets.
    private static int? LargestSize(string? sizes)
    {
        int? largest = null;
        foreach (var size in (sizes ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (size.Equals("any", StringComparison.OrdinalIgnoreCase))
            {
                return SharpEnough;
            }

            var sides = size.Split('x', 'X');
            if (sides.Length == 2
                && int.TryParse(sides[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
                && int.TryParse(sides[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height))
            {
                largest = Math.Max(largest ?? 0, Math.Max(width, height));
            }
        }

        return largest;
    }

    private static Uri? Resolve(Uri baseUrl, string? href) =>
        !string.IsNullOrWhiteSpace(href)
        && Uri.TryCreate(baseUrl, href.Trim(), out var url)
        && url.Scheme is "http" or "https" or "data"
            ? url
            : null;

    private static bool Has(string[] tokens, string token) =>
        Array.Exists(tokens, candidate => candidate.Equals(token, StringComparison.OrdinalIgnoreCase));

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
