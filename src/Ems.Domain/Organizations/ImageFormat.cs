using System.Text;

namespace Ems.Domain.Organizations;

/// <summary>
/// Tells what kind of image some bytes are by looking at how the file starts. We never go by a file name or a
/// Content-Type header for this, because either of those can say anything.
/// </summary>
public static class ImageFormat
{
    // An SVG's root element sits near the top, after at most an XML declaration, a comment or two and a doctype.
    private const int SvgLookahead = 4096;

    /// <summary>The image's media type, or <see langword="null"/> if it isn't a kind of image we can show.</summary>
    public static string? Detect(ReadOnlySpan<byte> content) => content switch
    {
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
        [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
        [0x47, 0x49, 0x46, 0x38, 0x37 or 0x39, 0x61, ..] => "image/gif",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
        [0x00, 0x00, 0x01, 0x00, ..] => "image/x-icon",
        _ when LooksLikeSvg(content) => "image/svg+xml",
        _ => null,
    };

    private static bool LooksLikeSvg(ReadOnlySpan<byte> content)
    {
        var head = Encoding.UTF8.GetString(content[..Math.Min(content.Length, SvgLookahead)]);
        var text = head.TrimStart('﻿', ' ', '\t', '\r', '\n');
        return text.StartsWith('<')
            && !text.Contains('\0', StringComparison.Ordinal)
            && text.Contains("<svg", StringComparison.OrdinalIgnoreCase);
    }
}
