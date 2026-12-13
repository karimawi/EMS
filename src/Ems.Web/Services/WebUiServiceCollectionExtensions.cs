using Ems.Web.Endpoints;

namespace Ems.Web.Services;

public static class WebUiServiceCollectionExtensions
{
    /// <summary>
    /// The pages, plus what only the server app has: icons and calendar files served from its own endpoints, and the
    /// background job that fetches missing company icons.
    /// </summary>
    public static IServiceCollection AddWebUi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddEmsUi(configuration);
        services.AddSingleton(new HostInfo());
        services.AddSingleton<IIconUrls, ServedIconUrls>();
        services.AddHostedService<CompanyIconWorker>();
        return services;
    }
}
