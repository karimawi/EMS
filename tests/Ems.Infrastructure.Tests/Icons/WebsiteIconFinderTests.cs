using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Ems.Domain.Organizations;
using Ems.Infrastructure.Icons;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ems.Infrastructure.Tests.Icons;

public sealed class WebsiteIconFinderTests : IDisposable
{
    private static readonly Uri Efg = new("https://efgholding.com/");
    private static readonly byte[] Favicon = TestImages.Ico(TestImages.Png(16, 16));
    private static readonly byte[] TouchIcon = TestImages.Png(180, 180);

    private readonly FakeWeb _web = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly IconOptions _options = new();
    private readonly WebsiteIconFinder _finder;

    public WebsiteIconFinderTests() =>
        _finder = new WebsiteIconFinder(
            new HttpClient(_web), _cache, new IconImageProcessor(), Options.Create(_options), NullLogger<WebsiteIconFinder>.Instance);

    public void Dispose() => _cache.Dispose();

    [Fact]
    public async Task Picks_the_sharpest_icon_the_page_offers()
    {
        _web.Page(Efg, """<link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/touch.png">""")
            .File("https://efgholding.com/favicon.ico", Favicon, "image/x-icon")
            .File("https://efgholding.com/touch.png", TouchIcon);

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal("https://efgholding.com/touch.png", icon?.Source.AbsoluteUri);
        Assert.Equal((180, 180), TestImages.SizeOf(icon!.Content));
    }

    [Fact]
    public async Task Makes_every_icon_a_square_of_at_most_800_pixels()
    {
        _web.Page(Efg, """<link rel="icon" sizes="1200x600" href="/logo.png">""")
            .File("https://efgholding.com/logo.png", TestImages.Png(1200, 600));

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal((800, 800), TestImages.SizeOf(icon!.Content));
        Assert.Equal(0, TestImages.PixelAt(icon.Content, 0, 0).Alpha);
    }

    [Fact]
    public async Task Measures_what_arrives_instead_of_trusting_what_the_page_claims()
    {
        _web.Page(Efg, """<link rel="icon" sizes="512x512" href="/claims-big.png"><link rel="apple-touch-icon" href="/touch.png">""")
            .File("https://efgholding.com/claims-big.png", TestImages.Png(32, 32))
            .File("https://efgholding.com/touch.png", TouchIcon);

        Assert.Equal("https://efgholding.com/touch.png", (await _finder.FindAsync(Efg))?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Falls_back_to_favicon_ico_when_the_page_names_no_icon()
    {
        _web.Page(Efg, "<html><head><title>EFG Holding</title></head></html>")
            .File("https://efgholding.com/favicon.ico", Favicon, "image/x-icon");

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal("https://efgholding.com/favicon.ico", icon?.Source.AbsoluteUri);
        Assert.Equal((16, 16), TestImages.SizeOf(icon!.Content));
    }

    [Fact]
    public async Task Asks_google_for_a_site_that_turns_robots_away()
    {
        // What cibeg.com does: no certificate for the bare domain, and a bot check instead of a page on www.
        _web.Page(new Uri("https://www.cibeg.com/"), """<html><head><script src="/_Incapsula_Resource?x=1"></script></head></html>""")
            .File("https://www.cibeg.com/favicon.ico", "<html>bot check</html>"u8.ToArray(), "text/html")
            .Host("t1.gstatic.com", TestImages.Png(152, 152));

        var icon = await _finder.FindAsync(new Uri("https://cibeg.com/"));

        Assert.Equal("t1.gstatic.com", icon?.Source.Host);
        Assert.Contains("url=https%3A%2F%2Fwww.cibeg.com", icon!.Source.Query, StringComparison.Ordinal);
        Assert.Equal((152, 152), TestImages.SizeOf(icon.Content));
    }

    [Fact]
    public async Task Prefers_google_when_the_site_only_has_a_tiny_favicon()
    {
        _web.Page(Efg, string.Empty)
            .File("https://efgholding.com/favicon.ico", Favicon, "image/x-icon")
            .Host("t1.gstatic.com", TestImages.Png(64, 64));

        Assert.Equal("t1.gstatic.com", (await _finder.FindAsync(Efg))?.Source.Host);
    }

    [Fact]
    public async Task Tries_duckduckgo_when_neither_the_site_nor_google_has_an_icon()
    {
        _web.Page(Efg, string.Empty).Host("icons.duckduckgo.com", Favicon, "image/x-icon");

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal("https://icons.duckduckgo.com/ip3/efgholding.com.ico", icon?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Asks_logo_dev_first_when_there_is_a_key_and_keeps_the_key_out_of_the_credit()
    {
        _options.LogoDevToken = "pk_test_key";
        _web.Host("img.logo.dev", TestImages.Png(800, 800));

        var icon = await _finder.FindAsync(new Uri("https://www.efgholding.com/"));

        Assert.Equal("https://img.logo.dev/efgholding.com", icon?.Source.AbsoluteUri);
        Assert.Equal((800, 800), TestImages.SizeOf(icon!.Content));
        var request = Assert.Single(_web.Requests);
        Assert.Contains("token=pk_test_key", request.Query, StringComparison.Ordinal);
        Assert.Contains("size=800", request.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Never_asks_logo_dev_without_a_key()
    {
        _web.Page(Efg, string.Empty).File("https://efgholding.com/favicon.ico", Favicon, "image/x-icon");

        await _finder.FindAsync(Efg);

        Assert.DoesNotContain(_web.Requests, request => request.Host == "img.logo.dev");
    }

    [Fact]
    public async Task Follows_redirects_and_resolves_links_against_where_it_ended_up()
    {
        _web.Redirect("https://www.efghldg.com/", "https://efgholding.com/en/")
            .Page(new Uri("https://efgholding.com/en/"), """<link rel="icon" href="icons/touch.png" sizes="180x180">""")
            .File("https://efgholding.com/en/icons/touch.png", TouchIcon);

        var icon = await _finder.FindAsync(new Uri("https://www.efghldg.com/"));

        Assert.Equal("https://efgholding.com/en/icons/touch.png", icon?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Tries_www_when_the_bare_domain_does_not_answer()
    {
        _web.Page(new Uri("https://www.cibeg.com/"), """<link rel="apple-touch-icon" href="/touch.png">""")
            .File("https://www.cibeg.com/touch.png", TouchIcon);

        var icon = await _finder.FindAsync(new Uri("https://cibeg.com/"));

        Assert.Equal("https://www.cibeg.com/touch.png", icon?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Will_not_follow_a_redirect_into_a_private_network()
    {
        _web.Redirect("https://efgholding.com/", "http://169.254.169.254/latest/meta-data/");

        Assert.Null(await _finder.FindAsync(Efg));
        Assert.DoesNotContain(_web.Requests, request => request.Host == "169.254.169.254");
    }

    [Fact]
    public async Task Skips_links_that_are_not_pictures_or_are_too_big()
    {
        _web.Page(Efg, """
                <link rel="icon" sizes="512x512" href="/huge.png">
                <link rel="icon" sizes="256x256" href="/error-page.png">
                <link rel="icon" sizes="200x200" href="/small.png">
                """)
            .File("https://efgholding.com/huge.png", [.. TouchIcon, .. new byte[CompanyIcon.MaxSourceBytes]])
            .File("https://efgholding.com/error-page.png", "<html>Oops</html>"u8.ToArray(), "text/html")
            .File("https://efgholding.com/small.png", TouchIcon);

        Assert.Equal("https://efgholding.com/small.png", (await _finder.FindAsync(Efg))?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Uses_the_icons_in_the_web_app_manifest()
    {
        _web.Page(Efg, """<link rel="manifest" href="/site.webmanifest">""")
            .File("https://efgholding.com/site.webmanifest", """{ "icons": [ { "src": "/icon-192.png", "sizes": "192x192" } ] }"""u8.ToArray(), "application/manifest+json")
            .File("https://efgholding.com/icon-192.png", TouchIcon);

        Assert.Equal("https://efgholding.com/icon-192.png", (await _finder.FindAsync(Efg))?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Takes_an_icon_inlined_in_the_page_and_credits_the_page()
    {
        _web.Page(Efg, $"""<link rel="icon" href="data:image/png;base64,{Convert.ToBase64String(TouchIcon)}">""");

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal(Efg, icon?.Source);
        Assert.Equal((180, 180), TestImages.SizeOf(icon!.Content));
    }

    [Fact]
    public async Task Remembers_what_it_found_so_the_site_is_only_asked_once()
    {
        _web.Page(Efg, string.Empty).File("https://efgholding.com/favicon.ico", Favicon, "image/x-icon");

        var first = await _finder.FindAsync(Efg);
        var requests = _web.Requests.Count;
        var again = await _finder.FindAsync(Efg);

        Assert.Equal(first?.Content, again?.Content);
        Assert.Equal(requests, _web.Requests.Count);
    }

    [Fact]
    public async Task A_site_that_cannot_be_reached_simply_has_no_icon()
    {
        _web.Unreachable = true;

        Assert.Null(await _finder.FindAsync(Efg));
    }

    /// <summary>A pretend internet. Each address answers however the test set it up, and every request is recorded.</summary>
    private sealed class FakeWeb : HttpMessageHandler
    {
        private readonly Dictionary<Uri, Func<HttpResponseMessage>> _routes = [];
        private readonly Dictionary<string, Func<HttpResponseMessage>> _hosts = [];

        public List<Uri> Requests { get; } = [];

        public bool Unreachable { get; set; }

        public FakeWeb Page(Uri url, string html) => Route(url, () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(html, Encoding.UTF8, "text/html"),
        });

        public FakeWeb File(string url, byte[] content, string mediaType = "image/png") => Route(new Uri(url), () =>
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = file };
        });

        /// <summary>Answers every address on <paramref name="host"/> with the same file.</summary>
        public FakeWeb Host(string host, byte[] content, string mediaType = "image/png")
        {
            _hosts[host] = () =>
            {
                var file = new ByteArrayContent(content);
                file.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = file };
            };
            return this;
        }

        public FakeWeb Redirect(string url, string location) => Route(new Uri(url), () =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.MovedPermanently);
            response.Headers.Location = new Uri(location);
            return response;
        });

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!;
            Requests.Add(url);
            if (Unreachable)
            {
                throw new HttpRequestException("No such host is known.");
            }

            return Task.FromResult(
                _routes.TryGetValue(url, out var respond) ? respond()
                : _hosts.TryGetValue(url.Host, out var host) ? host()
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private FakeWeb Route(Uri url, Func<HttpResponseMessage> respond)
        {
            _routes[url] = respond;
            return this;
        }
    }
}
