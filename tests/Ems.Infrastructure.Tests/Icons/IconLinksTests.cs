using System.Text;
using Ems.Infrastructure.Icons;

namespace Ems.Infrastructure.Tests.Icons;

public sealed class IconLinksTests
{
    private static readonly Uri Page = new("https://www.efgholding.com/en/home");

    [Fact]
    public void Reads_every_kind_of_icon_link_and_resolves_it_against_the_page()
    {
        const string html = """
            <html><head>
              <link rel="shortcut icon" href="/favicon.ico">
              <link rel="icon" type="image/png" sizes="16x16 32x32" href="img/icon-32.png">
              <LINK REL="Apple-Touch-Icon" SIZES="180x180" HREF="https://cdn.efgholding.com/touch.png">
              <link rel="mask-icon" href="/safari-pinned.svg" color="#124734">
              <link rel="stylesheet" href="/site.css">
              <link rel="manifest" href="/site.webmanifest">
            </head><body></body></html>
            """;

        var (icons, manifest) = IconLinks.FromHtml(html, Page);

        (string, IconSource, int?)[] expected =
        [
            ("https://www.efgholding.com/favicon.ico", IconSource.Favicon, null),
            ("https://www.efgholding.com/en/img/icon-32.png", IconSource.Favicon, 32),
            ("https://cdn.efgholding.com/touch.png", IconSource.AppleTouchIcon, 180),
        ];
        Assert.Equal(expected, icons.Select(icon => (icon.Url.AbsoluteUri, icon.Source, icon.Size)));
        Assert.Equal("https://www.efgholding.com/site.webmanifest", manifest?.AbsoluteUri);
    }

    [Fact]
    public void Resolves_links_against_a_base_element_when_the_page_has_one()
    {
        var (icons, _) = IconLinks.FromHtml(
            """<head><base href="https://static.efgholding.com/assets/"><link rel="icon" href="icon.svg"></head>""", Page);

        Assert.Equal("https://static.efgholding.com/assets/icon.svg", Assert.Single(icons).Url.AbsoluteUri);
    }

    [Fact]
    public void Keeps_icons_inlined_as_data_urls_but_not_other_schemes()
    {
        var (icons, _) = IconLinks.FromHtml(
            """<link rel="icon" href="data:image/png;base64,iVBORw0KGgo="><link rel="icon" href="javascript:alert(1)">""", Page);

        Assert.Equal("data", Assert.Single(icons).Url.Scheme);
    }

    [Fact]
    public void Ranks_svg_first_then_the_biggest_picture_then_the_fallback_favicon()
    {
        IconLink[] links =
        [
            IconLinks.DefaultFavicon(Page),
            new(new Uri("https://www.efgholding.com/favicon-32.png"), IconSource.Favicon, 32),
            new(new Uri("https://www.efgholding.com/touch.png"), IconSource.AppleTouchIcon),
            new(new Uri("https://www.efgholding.com/icon-1024.png"), IconSource.Manifest, 1024),
            new(new Uri("https://www.efgholding.com/logo"), IconSource.Favicon, MediaType: "image/svg+xml"),
            new(new Uri("https://www.efgholding.com/touch.png"), IconSource.Favicon, 16),
        ];

        Assert.Equal(
            ["/logo", "/icon-1024.png", "/touch.png", "/favicon-32.png", "/favicon.ico"],
            IconLinks.Rank(links).Select(link => link.Url.AbsolutePath));
    }

    [Fact]
    public void Reads_icons_from_a_web_app_manifest_but_skips_the_monochrome_ones()
    {
        var manifest = Encoding.UTF8.GetBytes("""
            {
              "name": "EFG Holding",
              "icons": [
                { "src": "/icons/192.png", "sizes": "192x192", "type": "image/png" },
                { "src": "icons/512.png", "sizes": "512x512", "purpose": "any maskable" },
                { "src": "/icons/mono.svg", "sizes": "any", "purpose": "monochrome" },
                { "sizes": "64x64" }
              ]
            }
            """);

        var icons = IconLinks.FromManifest(manifest, new Uri("https://www.efgholding.com/app/site.webmanifest"));

        Assert.Equal(
            [("https://www.efgholding.com/icons/192.png", 192), ("https://www.efgholding.com/app/icons/512.png", 512)],
            icons.Select(icon => (icon.Url.AbsoluteUri, icon.Size ?? 0)));
    }

    [Fact]
    public void Shrugs_off_a_manifest_that_is_not_valid_json()
    {
        Assert.Empty(IconLinks.FromManifest("<html>Not found</html>"u8.ToArray(), Page));
    }
}
