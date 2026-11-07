using Ems.Application.Abstractions;
using Ems.Domain.Organizations;
using SkiaSharp;

namespace Ems.Infrastructure.Icons;

/// <summary>
/// Squares icons with SkiaSharp. PNG, JPEG, GIF, WebP, BMP and ICO become a square PNG; an ICO gives its largest
/// picture. An SVG is kept as it is: it's already sharp at any size, and browsers show it safely, which a server-side
/// SVG renderer handling uploads from anyone might not.
/// </summary>
internal sealed class IconImageProcessor : IIconImageProcessor
{
    // No icon needs more than this. Anything larger is refused before it's decoded, so a small file that claims to be
    // a huge picture can't make the server allocate gigabytes.
    private const int MaxSourcePixels = 4096;

    private const int SmallestSize = 16;

    public SquareIcon? MakeSquare(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Length > CompanyIcon.MaxSourceBytes)
        {
            return null;
        }

        switch (ImageFormat.Detect(content))
        {
            case null:
                return null;
            case "image/svg+xml":
                return content.Length <= CompanyIcon.MaxBytes ? new SquareIcon(content, CompanyIcon.MaxPixels) : null;
        }

        using var bitmap = Decode(content);
        if (bitmap is null)
        {
            return null;
        }

        // Never scale up: a 64-pixel favicon stays 64 pixels, padded to a square. A big logo comes down to 800, and
        // further if the PNG would be too heavy to keep.
        var side = Math.Min(Math.Max(bitmap.Width, bitmap.Height), CompanyIcon.MaxPixels);
        while (true)
        {
            var png = Square(bitmap, side);
            if (png.Length <= CompanyIcon.MaxBytes)
            {
                return new SquareIcon(png, side);
            }

            if (side <= SmallestSize)
            {
                return null;
            }

            side = Math.Max(SmallestSize, side * 3 / 4);
        }
    }

    private static SKBitmap? Decode(byte[] content)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);
        if (codec is null
            || codec.Info.Width is <= 0 or > MaxSourcePixels
            || codec.Info.Height is <= 0 or > MaxSourcePixels)
        {
            return null;
        }

        // Decoding a broken file returns null rather than throwing, as long as the header made sense.
        var bitmap = SKBitmap.Decode(codec, codec.Info.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Premul));
        return bitmap is { Width: > 0, Height: > 0 } ? bitmap : null;
    }

    private static byte[] Square(SKBitmap bitmap, int side)
    {
        var scale = (float)side / Math.Max(bitmap.Width, bitmap.Height);
        var width = Math.Max(1f, MathF.Round(bitmap.Width * scale));
        var height = Math.Max(1f, MathF.Round(bitmap.Height * scale));

        using var surface = SKSurface.Create(new SKImageInfo(side, side, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        using var image = SKImage.FromBitmap(bitmap);
        var target = SKRect.Create((side - width) / 2f, (side - height) / 2f, width, height);
        canvas.DrawImage(image, target, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var snapshot = surface.Snapshot();
        using var png = snapshot.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
