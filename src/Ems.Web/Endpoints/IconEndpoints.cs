using Ems.Application.Organizations;
using Microsoft.AspNetCore.Diagnostics;

namespace Ems.Web.Endpoints;

/// <summary>Serves the company icons we've saved.</summary>
internal static class IconEndpoints
{
    /// <summary>
    /// Maps <c>/icons/{id}</c>. An icon never changes once it's saved, so browsers can cache it for good. The other
    /// headers stop an SVG from running any script inside it, even if someone opens the icon's address directly.
    /// </summary>
    public static IEndpointRouteBuilder MapCompanyIcons(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/icons/{id:guid}", async (Guid id, ICompanyIconService icons, HttpContext context, CancellationToken cancellationToken) =>
        {
            if (await icons.GetAsync(id, cancellationToken) is not { } icon)
            {
                // A missing picture should stay a plain 404 instead of turning into our not-found page.
                if (context.Features.Get<IStatusCodePagesFeature>() is { } statusPages)
                {
                    statusPages.Enabled = false;
                }

                return Results.NotFound();
            }

            var headers = context.Response.Headers;
            headers.CacheControl = "public, max-age=31536000, immutable";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
            return Results.File(icon.Content, icon.ContentType);
        });

        return endpoints;
    }
}
