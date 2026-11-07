namespace Ems.Infrastructure.Icons;

/// <summary>Settings for finding company icons.</summary>
public sealed class IconOptions
{
    public const string SectionName = "Icons";

    /// <summary>
    /// A logo.dev publishable key (it starts with <c>pk_</c>). With one, logo.dev's curated logos come first. Without
    /// one, icons come from the companies' own websites, then Google's and DuckDuckGo's public favicon services.
    /// </summary>
    public string? LogoDevToken { get; set; }
}
