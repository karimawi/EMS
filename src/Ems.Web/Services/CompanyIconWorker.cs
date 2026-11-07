using Ems.Application.Organizations;

namespace Ems.Web.Services;

/// <summary>
/// Fetches icons for hotels and companies that arrived without one (the sample event, ems-demo load, imports) shortly
/// after the app starts, then every quarter of an hour, so nobody has to open and save each one.
/// </summary>
internal sealed partial class CompanyIconWorker(ICompanyIconBackfill backfill, ILogger<CompanyIconWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstLook = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstLook, stoppingToken);
            using var timer = new PeriodicTimer(Every);
            do
            {
                try
                {
                    await backfill.FillMissingAsync(stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    // A database that isn't there yet, say. The next round tries again.
                    LogFailed(logger, exception);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The app is stopping.
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Couldn't fetch the missing company icons this time.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
