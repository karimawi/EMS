using Ems.Application.Organizations;

namespace Ems.Web.Services;

/// <summary>Where the browser loads a company icon from.</summary>
public interface IIconUrls
{
    /// <summary>A saved icon.</summary>
    string UrlOf(Guid iconId);

    /// <summary>An icon just found on a website, before anything is saved.</summary>
    string PreviewOf(DetectedIcon found);
}
