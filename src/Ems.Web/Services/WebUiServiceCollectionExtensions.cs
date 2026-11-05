namespace Ems.Web.Services;

public static class WebUiServiceCollectionExtensions
{
    public static IServiceCollection AddWebUi(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ReportingOptions>(configuration.GetSection(ReportingOptions.SectionName));
        services.AddScoped<Feedback>();
        services.AddScoped<BrowserFiles>();
        return services;
    }
}
