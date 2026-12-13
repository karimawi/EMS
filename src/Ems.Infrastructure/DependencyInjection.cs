using System.Net;
using Ems.Application.Abstractions;
using Ems.Infrastructure.Icons;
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

        services.AddInfrastructureCore((_, options) => options.UseSqlServer(connectionString, sql => sql
            .EnableRetryOnFailure()
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.Configure<SsisOptions>(configuration.GetSection(SsisOptions.SectionName));
        services.AddSingleton<ISsisInbox, SsisInbox>();

        services.AddMemoryCache();
        services.Configure<IconOptions>(configuration.GetSection(IconOptions.SectionName));
        services.AddSingleton<IIconImageProcessor, IconImageProcessor>();
        services.AddHttpClient<IWebsiteIconFinder, WebsiteIconFinder>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; EFGEventsIconFinder/1.0)");
                client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,image/*;q=0.9,*/*;q=0.5");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // The finder follows redirects itself, so it can check each address before going there.
                AllowAutoRedirect = false,
                AutomaticDecompression = DecompressionMethods.All,
                ConnectTimeout = TimeSpan.FromSeconds(5),
                ConnectCallback = PublicNetwork.ConnectAsync,
            });

        services.AddHealthChecks().AddDbContextCheck<EmsDbContext>("database");

        return services;
    }

    /// <summary>
    /// The part every host shares, whatever database it runs on: the context factory over that database, change
    /// notifications and the CSV readers. <see cref="AddInfrastructure"/> uses it with SQL Server; the browser demo
    /// uses it with SQLite and brings its own icon finder, image processor and SSIS inbox.
    /// </summary>
    public static IServiceCollection AddInfrastructureCore(this IServiceCollection services, Action<IServiceProvider, DbContextOptionsBuilder> configureDatabase)
    {
        services.AddDbContextFactory<EmsDbContext>(configureDatabase);
        services.AddSingleton<IEmsDbContextFactory, EmsDbContextFactory>();
        services.AddSingleton<IChangeNotifier, InProcessChangeNotifier>();
        services.AddSingleton<IHotelCsvReader, CsvHotelReader>();
        services.AddSingleton<IParticipantCsvReader, CsvParticipantReader>();
        return services;
    }
}
