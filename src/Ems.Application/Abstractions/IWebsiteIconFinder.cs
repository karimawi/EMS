namespace Ems.Application.Abstractions;

/// <summary>An image we found on a company's website, and exactly where it came from.</summary>
public sealed record FoundIcon(byte[] Content, Uri Source);

/// <summary>Looks for a company's icon on its website. Infrastructure does the actual downloading.</summary>
public interface IWebsiteIconFinder
{
    /// <summary>The best icon the site offers, or <see langword="null"/> if it doesn't have one we can use.</summary>
    /// <remarks>
    /// A site that's down, slow or odd simply counts as having no icon. Cancelling is the only thing that comes back
    /// as an exception.
    /// </remarks>
    Task<FoundIcon?> FindAsync(Uri website, CancellationToken cancellationToken = default);
}
