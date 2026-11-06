using Ems.Domain.Common;

namespace Ems.Domain.Organizations;

/// <summary>
/// A business we deal with: a hotel, an investor or a company that presents. Any of them can have a website, and the
/// icon we show for them comes from that website unless somebody uploads their own.
/// </summary>
public abstract class Organization : Entity
{
    /// <summary>The website, tidied up. See <see cref="WebAddress"/>.</summary>
    public string? Website { get; private set; }

    /// <summary>The icon we found on their website, if we found one.</summary>
    public Guid? DetectedIconId { get; private set; }

    /// <summary>An icon somebody uploaded for them. It wins over the one from the website.</summary>
    public Guid? CustomIconId { get; private set; }

    /// <summary>The icon to show: their own upload if there is one, otherwise the one from their website.</summary>
    public Guid? IconId => CustomIconId ?? DetectedIconId;

    /// <summary>Uses an icon we found on their website.</summary>
    public void UseDetectedIcon(CompanyIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        if (Website is null)
        {
            throw new DomainException("There's no website to take an icon from.");
        }

        if (icon.SourceUrl is null)
        {
            throw new DomainException("That icon was uploaded, not found on the website.");
        }

        DetectedIconId = icon.Id;
        WebsiteOrIconChanged();
    }

    /// <summary>Uses an icon somebody uploaded instead of the one from the website.</summary>
    public void UseCustomIcon(CompanyIcon icon)
    {
        ArgumentNullException.ThrowIfNull(icon);
        CustomIconId = icon.Id;
        WebsiteOrIconChanged();
    }

    /// <summary>Forgets the uploaded icon, so the one from the website shows again.</summary>
    public void ResetIcon()
    {
        if (CustomIconId is not null)
        {
            CustomIconId = null;
            WebsiteOrIconChanged();
        }
    }

    /// <summary>Sets the website. If it's really a different address, the icon we found on the old one goes too.</summary>
    protected void SetWebsite(string? website)
    {
        var tidy = WebAddress.Normalize(website);
        if (tidy == Website)
        {
            return;
        }

        Website = tidy;
        DetectedIconId = null;
        WebsiteOrIconChanged();
    }

    /// <summary>Runs after the website or the icon changes, for organizations that need to know.</summary>
    protected virtual void WebsiteOrIconChanged()
    {
    }
}
