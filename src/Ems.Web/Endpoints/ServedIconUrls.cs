using Ems.Application.Organizations;
using Ems.Web.Services;

namespace Ems.Web.Endpoints;

/// <summary>
/// Saved icons come from this app's own <c>icons/{id}</c> endpoint (see <see cref="IconEndpoints"/>), and a found
/// icon is shown from the bytes the server fetched, until it's saved.
/// </summary>
internal sealed class ServedIconUrls : IIconUrls
{
    public string UrlOf(Guid iconId) => $"icons/{iconId}";

    public string PreviewOf(DetectedIcon found)
    {
        ArgumentNullException.ThrowIfNull(found);
        return found.Image.ToDataUrl();
    }
}
