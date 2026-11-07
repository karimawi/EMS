using Ems.Application.Invites;

namespace Ems.Web.Services;

public static class WebUiServiceCollectionExtensions
{
    public static IServiceCollection AddWebUi(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ReportingOptions>(configuration.GetSection(ReportingOptions.SectionName));
        services.Configure<EventOptions>(configuration.GetSection(EventOptions.SectionName));
        services.AddScoped<Feedback>();
        services.AddScoped<BrowserFiles>();
        services.AddHostedService<CompanyIconWorker>();
        return services;
    }
}
