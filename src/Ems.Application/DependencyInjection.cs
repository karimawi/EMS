using Ems.Application.Dashboard;
using Ems.Application.Hotels;
using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Scheduling;
using Ems.Application.Search;
using Ems.Application.Sectors;
using Ems.Domain.Participants;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ems.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<HotelInputValidator>(ServiceLifetime.Singleton);

        services.AddScoped<IHotelService, HotelService>();
        services.AddScoped<IHotelImportService, HotelImportService>();
        services.AddScoped<IIngestionService, IngestionService>();
        services.AddScoped<ISectorService, SectorService>();
        services.AddScoped<IParticipantService<Investor>, ParticipantService<Investor>>();
        services.AddScoped<IParticipantService<Presenter>, ParticipantService<Presenter>>();
        services.AddScoped<ICompanyIconService, CompanyIconService>();
        services.AddSingleton<ICompanyIconBackfill, CompanyIconBackfill>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IInviteService, InviteService>();
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IScheduleSheetService, ScheduleSheetService>();
        services.AddScoped<IEventDayService, EventDayService>();
        services.AddOptions<EventOptions>();
        services.AddSingleton<EventCalendar>();

        return services;
    }
}
