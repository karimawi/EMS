using Ems.Application.Invites;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Ems.Web.Services;

public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// What the pages need from whichever host runs them, the server app or the browser demo: MudBlazor, the snackbar
    /// feedback, file downloads, and the event and reporting settings.
    /// </summary>
    public static IServiceCollection AddEmsUi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMudServices(options =>
        {
            options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
            options.SnackbarConfiguration.PreventDuplicates = true;
            options.SnackbarConfiguration.VisibleStateDuration = 4500;
        });
        services.Configure<ReportingOptions>(configuration.GetSection(ReportingOptions.SectionName));
        services.Configure<EventOptions>(configuration.GetSection(EventOptions.SectionName));
        services.AddScoped<Feedback>();
        services.AddScoped<BrowserFiles>();
        services.AddScoped<CalendarFiles>();
        return services;
    }
}
