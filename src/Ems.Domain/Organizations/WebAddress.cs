using System.Diagnostics.CodeAnalysis;
using Ems.Domain.Common;

namespace Ems.Domain.Organizations;

/// <summary>
/// A company's website. People type these every which way ("EFGHolding.com", "https://efgholding.com/"), so we tidy
/// them into one form. We also only take public web addresses, since that's where we go looking for the icon.
/// </summary>
public static class WebAddress
{
    public const int MaxLength = 300;

    // Names that only mean something on a private network. Nothing public lives under them.
    private static readonly string[] PrivateSuffixes = [".local", ".localhost", ".internal", ".home.arpa"];

    /// <summary>Reads what someone typed into a website box. A bare domain gets https:// in front of it.</summary>
    public static bool TryParse(string? value, [NotNullWhen(true)] out Uri? website)
    {
        website = null;
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "https://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var parsed) || !IsPublicWebAddress(parsed))
        {
            return false;
        }

        // Keep the path, because some companies have a home page per region, but drop any query or fragment.
        var tidy = new UriBuilder(parsed) { Query = string.Empty, Fragment = string.Empty }.Uri;
        if (tidy.AbsoluteUri.Length > MaxLength)
        {
            return false;
        }

        website = tidy;
        return true;
    }

    /// <summary>
    /// True for an http or https address on an ordinary domain name and the standard port, with no user name in it.
    /// That rules out IP addresses and names like "localhost" or "intranet", which nothing public lives on.
    /// </summary>
    public static bool IsPublicWebAddress(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return address.IsAbsoluteUri
            && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp)
            && address.HostNameType == UriHostNameType.Dns
            && address.Host.Contains('.', StringComparison.Ordinal)
            && !PrivateSuffixes.Any(suffix => address.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            && address.IsDefaultPort
            && address.UserInfo.Length == 0;
    }

    /// <summary>The tidy form we store, or <see langword="null"/> for a blank value.</summary>
    internal static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return TryParse(value, out var website)
            ? website.AbsoluteUri
            : throw new DomainException($"\"{value.Trim()}\" doesn't look like a website address.");
    }
}
