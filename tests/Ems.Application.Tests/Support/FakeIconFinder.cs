using Ems.Application.Abstractions;

namespace Ems.Application.Tests.Support;

/// <summary>
/// Stands in for the real icon finder, so a test decides what each website "has" without going online. It also keeps
/// track of which sites were looked up.
/// </summary>
internal sealed class FakeIconFinder : IWebsiteIconFinder
{
    private readonly Dictionary<Uri, FoundIcon> _icons = [];

    public List<Uri> Lookups { get; } = [];

    /// <summary>Makes <paramref name="website"/> offer <paramref name="content"/> as its icon.</summary>
    public void Offer(string website, byte[] content)
    {
        var home = new Uri(website);
        _icons[home] = new FoundIcon(content, new Uri(home, "/apple-touch-icon.png"));
    }

    public Task<FoundIcon?> FindAsync(Uri website, CancellationToken cancellationToken = default)
    {
        Lookups.Add(website);
        return Task.FromResult(_icons.GetValueOrDefault(website));
    }
}

/// <summary>The smallest files that still count as images, which is all most icon tests need.</summary>
internal static class Images
{
    public static byte[] Png(byte marker = 0) => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, marker];

    public static byte[] Gif(byte marker = 0) => [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, marker];

    /// <summary>A real one-pixel GIF, for uploads, which get decoded and squared.</summary>
    public static byte[] RealGif() =>
    [
        0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00, 0x21,
        0xF9, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x44,
        0x01, 0x00, 0x3B,
    ];
}
