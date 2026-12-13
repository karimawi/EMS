using Ems.Application.Abstractions;
using Ems.Domain.Organizations;

namespace Ems.Demo.Services;

/// <summary>
/// The server app squares uploaded pictures with SkiaSharp, which doesn't run in the browser. The demo keeps them as
/// they are, so long as they're a picture format we accept; the page shows them centred in a square anyway.
/// </summary>
public sealed class DemoIconProcessor : IIconImageProcessor
{
    public SquareIcon? MakeSquare(byte[] content) =>
        ImageFormat.Detect(content) is null ? null : new SquareIcon(content, CompanyIcon.MaxPixels);
}
