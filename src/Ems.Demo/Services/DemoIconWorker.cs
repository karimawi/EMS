using Ems.Application.Organizations;

namespace Ems.Demo.Services;

/// <summary>
/// The demo's version of the server app's CompanyIconWorker, since a page has no background services: it looks for
/// missing icons as soon as the page opens, then every quarter of an hour, for hotels and companies imported since.
/// </summary>
public sealed partial class DemoIconWorker(ICompanyIconBackfill backfill, ILogger<DemoIconWorker> logger)
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(15);

    public async Task RunAsync()
    {
        using var timer = new PeriodicTimer(Every);
        do
        {
            try
            {
                await backfill.FillMissingAsync();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync());
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Couldn't look for the missing company icons this time.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
