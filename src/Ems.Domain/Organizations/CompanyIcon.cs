using Ems.Domain.Common;

namespace Ems.Domain.Organizations;

/// <summary>
/// A company's icon. It's either one we found on their website or one somebody uploaded. Icons never change once
/// they're saved, so a new picture is always a new icon, and anything that points at an icon by id can cache it.
/// </summary>
public sealed class CompanyIcon
{
    /// <summary>Plenty for an icon. Anything bigger is almost certainly a photo or a banner.</summary>
    public const int MaxBytes = 256 * 1024;

    /// <summary>
    /// The biggest picture we'll take in, before it's squared and scaled down. Large logos are fine; they come out at
    /// <see cref="MaxPixels"/> pixels a side.
    /// </summary>
    public const int MaxSourceBytes = 2 * 1024 * 1024;

    /// <summary>Icons are square and at most this many pixels a side, the way logo.dev serves logos.</summary>
    public const int MaxPixels = 800;

    public const int ContentTypeMaxLength = 32;

    public const int SourceUrlMaxLength = 2048;

    private CompanyIcon()
    {
    }

    private CompanyIcon(byte[] content, string contentType, string? sourceUrl, DateTime createdAtUtc)
    {
        Id = Guid.CreateVersion7();
        Content = content;
        ContentType = contentType;
        SourceUrl = sourceUrl;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public byte[] Content { get; private set; } = null!;

    /// <summary>Worked out from the bytes themselves, so it's always the real type of the image.</summary>
    public string ContentType { get; private set; } = null!;

    /// <summary>Where on the web we found it, or <see langword="null"/> if somebody uploaded it.</summary>
    public string? SourceUrl { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Turns some bytes into an icon, as long as they really are an image we can show.</summary>
    /// <param name="content">The image file.</param>
    /// <param name="source">Where we found it on the web, or <see langword="null"/> for an upload.</param>
    /// <param name="createdAtUtc">When we got it.</param>
    public static CompanyIcon Create(byte[] content, Uri? source, DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length > MaxBytes)
        {
            throw new DomainException($"Icons can be up to {MaxBytes / 1024} KB, and this one is {Math.Ceiling(content.Length / 1024.0)} KB.");
        }

        var contentType = ImageFormat.Detect(content)
            ?? throw new DomainException("That isn't a PNG, JPEG, GIF, WebP, ICO or SVG image.");

        var sourceUrl = source?.AbsoluteUri;
        if (sourceUrl?.Length > SourceUrlMaxLength)
        {
            throw new DomainException($"An icon's web address can be up to {SourceUrlMaxLength} characters long.");
        }

        return new CompanyIcon(content, contentType, sourceUrl, createdAtUtc);
    }
}
