using SkiaSharp;

namespace Ems.Infrastructure.Tests.Icons;

/// <summary>Real pictures for the icon tests, made on the spot.</summary>
internal static class TestImages
{
    /// <summary>A PNG filled with one colour, green unless said otherwise.</summary>
    public static byte[] Png(int width, int height, SKColor? color = null)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        bitmap.Erase(color ?? new SKColor(0x12, 0x47, 0x34));
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    /// <summary>A PNG of random noise, which doesn't compress: the heaviest a picture of that size can be.</summary>
    public static byte[] Noise(int side)
    {
        var random = new Random(7);
        using var bitmap = new SKBitmap(side, side, SKColorType.Rgba8888, SKAlphaType.Opaque);
        for (var y = 0; y < side; y++)
        {
            for (var x = 0; x < side; x++)
            {
                bitmap.SetPixel(x, y, new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)));
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    /// <summary>An .ico file holding the given PNGs, the way modern favicons are packed.</summary>
    public static byte[] Ico(params byte[][] pngs)
    {
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)pngs.Length);
        var offset = 6 + (16 * pngs.Length);
        foreach (var png in pngs)
        {
            var (width, height) = SizeOf(png);
            writer.Write((byte)(width >= 256 ? 0 : width));
            writer.Write((byte)(height >= 256 ? 0 : height));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(png.Length);
            writer.Write(offset);
            offset += png.Length;
        }

        foreach (var png in pngs)
        {
            writer.Write(png);
        }

        writer.Flush();
        return file.ToArray();
    }

    public static (int Width, int Height) SizeOf(byte[] picture)
    {
        using var codec = SKCodec.Create(new MemoryStream(picture));
        return (codec.Info.Width, codec.Info.Height);
    }

    public static SKColor PixelAt(byte[] picture, int x, int y)
    {
        using var bitmap = SKBitmap.Decode(picture);
        return bitmap.GetPixel(x, y);
    }
}
