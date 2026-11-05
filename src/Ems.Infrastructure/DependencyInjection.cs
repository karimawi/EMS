using Ems.Application.Abstractions;
using Ems.Infrastructure.Import;
using Ems.Infrastructure.Messaging;
using Ems.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ems.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Ems";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"The '{ConnectionStringName}' connection string is not configured.");

        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        services.AddDbContextFactory<EmsDbContext>(options => options.UseSqlServer(connectionString, sql => sql
            .EnableRetryOnFailure()
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.AddSingleton<IEmsDbContextFactory, EmsDbContextFactory>();
        services.AddSingleton<IChangeNotifier, InProcessChangeNotifier>();
        services.AddSingleton<IHotelCsvReader, CsvHotelReader>();

        services.AddHealthChecks().AddDbContextCheck<EmsDbContext>("database");

        return services;
    }
}
