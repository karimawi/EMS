using System.Text;
using Ems.Domain.Organizations;
using Ems.Infrastructure.Icons;
using SkiaSharp;

namespace Ems.Infrastructure.Tests.Icons;

public sealed class IconImageProcessorTests
{
    private readonly IconImageProcessor _processor = new();

    [Fact]
    public void Squares_a_wide_logo_on_a_transparent_background_at_800_pixels_at_most()
    {
        var square = _processor.MakeSquare(TestImages.Png(1200, 600, SKColors.Orange));

        Assert.NotNull(square);
        Assert.Equal(800, square.Size);
        Assert.Equal("image/png", ImageFormat.Detect(square.Content));
        Assert.Equal((800, 800), TestImages.SizeOf(square.Content));
        Assert.Equal(0, TestImages.PixelAt(square.Content, 0, 0).Alpha); // the padding above the logo
        Assert.Equal(SKColors.Orange, TestImages.PixelAt(square.Content, 400, 400));
    }

    [Fact]
    public void Never_makes_a_small_icon_bigger_than_it_is()
    {
        var square = _processor.MakeSquare(TestImages.Png(64, 32));

        Assert.Equal((64, 64), TestImages.SizeOf(square!.Content));
    }

    [Fact]
    public void Takes_the_largest_picture_in_an_ico_file()
    {
        var ico = TestImages.Ico(TestImages.Png(16, 16), TestImages.Png(48, 48));

        var square = _processor.MakeSquare(ico);

        Assert.Equal(48, square?.Size);
        Assert.Equal("image/png", ImageFormat.Detect(square!.Content));
    }

    [Fact]
    public void Keeps_an_svg_as_it_is_since_it_is_sharp_at_any_size()
    {
        var svg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><rect width="10" height="10"/></svg>"""u8.ToArray();

        var square = _processor.MakeSquare(svg);

        Assert.Equal(svg, square?.Content);
        Assert.Equal(CompanyIcon.MaxPixels, square?.Size);
    }

    [Fact]
    public void Shrinks_a_picture_that_would_be_too_heavy_to_keep()
    {
        var square = _processor.MakeSquare(TestImages.Noise(600));

        Assert.NotNull(square);
        Assert.True(square.Content.Length <= CompanyIcon.MaxBytes);
        Assert.True(square.Size < 600);
        Assert.Equal((square.Size, square.Size), TestImages.SizeOf(square.Content));
    }

    [Fact]
    public void Refuses_files_that_only_start_like_a_picture()
    {
        byte[] fakePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        Assert.Null(_processor.MakeSquare(fakePng));
        Assert.Null(_processor.MakeSquare(Encoding.UTF8.GetBytes("<html>Not a picture</html>")));
        Assert.Null(_processor.MakeSquare(new byte[CompanyIcon.MaxSourceBytes + 1]));
    }
}
