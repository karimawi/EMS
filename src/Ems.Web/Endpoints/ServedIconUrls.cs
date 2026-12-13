using Ems.Web.Services;

namespace Ems.Web.Endpoints;

/// <summary>Saved icons come from this app's own <c>icons/{id}</c> endpoint (see <see cref="IconEndpoints"/>).</summary>
internal sealed class ServedIconUrls : IIconUrls
{
    public string UrlOf(Guid iconId) => $"icons/{iconId}";
}
