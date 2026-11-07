namespace Ems.Application.Abstractions;

/// <summary>An icon made ready to save: a square picture, and how many pixels a side it is.</summary>
/// <param name="Content">A PNG, or an SVG kept as it was.</param>
/// <param name="Size">Pixels a side. An SVG counts as the largest size, since it's sharp at any size.</param>
public sealed record SquareIcon(byte[] Content, int Size);

/// <summary>
/// Turns a picture in any format we accept into a square icon of at most
/// <see cref="Domain.Organizations.CompanyIcon.MaxPixels"/> pixels a side, the way logo.dev serves logos: centred on a
/// transparent background, never stretched and never made bigger than it really is. Infrastructure does the decoding.
/// </summary>
public interface IIconImageProcessor
{
    /// <summary>The square icon, or <see langword="null"/> if the bytes aren't a picture we can read.</summary>
    SquareIcon? MakeSquare(byte[] content);
}
