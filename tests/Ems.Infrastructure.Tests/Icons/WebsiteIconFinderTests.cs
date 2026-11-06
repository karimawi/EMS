using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Ems.Infrastructure.Icons;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ems.Infrastructure.Tests.Icons;

public sealed class WebsiteIconFinderTests : IDisposable
{
    private static readonly Uri Efg = new("https://efgholding.com/");
    private static readonly byte[] Favicon = [0x00, 0x00, 0x01, 0x00, 0x02];
    private static readonly byte[] TouchIcon = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];

    private readonly FakeWeb _web = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly WebsiteIconFinder _finder;

    public WebsiteIconFinderTests() =>
        _finder = new WebsiteIconFinder(new HttpClient(_web), _cache, NullLogger<WebsiteIconFinder>.Instance);

    public void Dispose() => _cache.Dispose();

    [Fact]
    public async Task Picks_the_sharpest_icon_the_page_offers()
    {
        _web.Page(Efg, """<link rel="icon" href="/favicon.ico"><link rel="apple-touch-icon" href="/touch.png">""")
            .File("https://efgholding.com/favicon.ico", Favicon)
            .File("https://efgholding.com/touch.png", TouchIcon);

        var icon = await _finder.FindAsync(Efg);

        Assert.Equal(TouchIcon, icon?.Content);
        Assert.Equal("https://efgholding.com/touch.png", icon?.Source.AbsoluteUri);
    }

    [Fact]
    public async Task Falls_back_to_favicon_ico_when_the_page_names_no_icon()
    {
        _web.Page(Efg, "<html><head><title>EFG Holding</title></head></html>")
            .File("https://efgholding.com/favicon.ico", Favicon);

        Assert.Equal(Favicon, (await _finder.FindAsync(Efg))?.Content);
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
    public async Task Skips_links_that_are_not_images_or_are_too_big()
    {
        _web.Page(Efg, """
                <link rel="icon" sizes="512x512" href="/huge.png">
                <link rel="icon" sizes="256x256" href="/error-page.png">
                <link rel="icon" sizes="64x64" href="/small.png">
                """)
            .File("https://efgholding.com/huge.png", [.. TouchIcon, .. new byte[300 * 1024]])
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

        Assert.Equal(TouchIcon, icon?.Content);
        Assert.Equal(Efg, icon?.Source);
    }

    [Fact]
    public async Task Remembers_what_it_found_so_the_site_is_only_asked_once()
    {
        _web.Page(Efg, string.Empty).File("https://efgholding.com/favicon.ico", Favicon);

        await _finder.FindAsync(Efg);
        var requests = _web.Requests.Count;
        var again = await _finder.FindAsync(Efg);

        Assert.Equal(Favicon, again?.Content);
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

            return Task.FromResult(_routes.TryGetValue(url, out var respond) ? respond() : new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private FakeWeb Route(Uri url, Func<HttpResponseMessage> respond)
        {
            _routes[url] = respond;
            return this;
        }
    }
}
