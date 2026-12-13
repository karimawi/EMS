namespace Ems.Web.Services;

/// <summary>Where the browser loads a saved company icon from.</summary>
public interface IIconUrls
{
    string UrlOf(Guid iconId);
}
