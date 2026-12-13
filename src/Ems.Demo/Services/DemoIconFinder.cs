using Ems.Application.Abstractions;
using Microsoft.JSInterop;

namespace Ems.Demo.Services;

/// <summary>
/// A page can't read other websites, so the demo can't look for icons the way the server app does. It asks the place
/// the server app falls back on instead, Google's favicon service, whose pictures a page may show but not read. What
/// gets saved is a transparent placeholder with the service's address as its source, and <see cref="DemoIconUrls"/>
/// shows that address.
/// </summary>
public sealed class DemoIconFinder(IJSRuntime js) : IWebsiteIconFinder, IAsyncDisposable
{
    /// <summary>The service's address for a site, the same one the server app uses.</summary>
    private const string Service = "https://t1.gstatic.com/faviconV2?client=SOCIAL&type=FAVICON&fallback_opts=TYPE,SIZE,URL&size=256&url=";

    // For a site it doesn't know, the service sends a globe this many pixels wide, and the server app shows initials.
    private const int UnknownSite = 16;

    private const int TimeoutMs = 10_000;

    // A transparent PNG one pixel square.
    private static readonly byte[] Placeholder =
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAC0lEQVR42mNgAAIAAAUAAen63NgAAAAASUVORK5CYII=");

    private readonly Lazy<Task<IJSObjectReference>> _module = new(() => js.InvokeAsync<IJSObjectReference>("import", "./js/demo-icons.js").AsTask());

    /// <summary>Whether a saved icon came from this finder, so its address is the picture.</summary>
    public static bool IsFavicon(string? source) => source?.StartsWith(Service, StringComparison.Ordinal) == true;

    public async Task<FoundIcon?> FindAsync(Uri website, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(website);
        var source = new Uri(Service + Uri.EscapeDataString(website.GetLeftPart(UriPartial.Authority)));
        var module = await _module.Value;
        var width = await module.InvokeAsync<int>("widthOf", cancellationToken, source.AbsoluteUri, TimeoutMs);
        return width > UnknownSite ? new FoundIcon([.. Placeholder], source) : null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module.IsValueCreated)
        {
            await (await _module.Value).DisposeAsync();
        }
    }
}
