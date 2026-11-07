using System.Collections.Concurrent;
using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Organizations;

/// <summary>
/// Finds icons for hotels and companies that have a website but no icon yet: ones that never went through a form,
/// like the sample event, a demo loaded with ems-demo, or an SSIS import. A website without a usable icon isn't asked
/// again for a few hours.
/// </summary>
public interface ICompanyIconBackfill
{
    /// <summary>Looks at every website still without an icon.</summary>
    /// <returns>How many hotels and companies got an icon.</returns>
    Task<int> FillMissingAsync(CancellationToken cancellationToken = default);
}

internal sealed partial class CompanyIconBackfill(
    IEmsDbContextFactory dbFactory,
    IServiceScopeFactory scopes,
    IChangeNotifier notifier,
    TimeProvider clock,
    ILogger<CompanyIconBackfill> logger) : ICompanyIconBackfill, IDisposable
{
    private static readonly TimeSpan AskAgainAfter = TimeSpan.FromHours(6);

    private readonly ConcurrentDictionary<string, DateTime> _misses = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _running = new(1, 1);

    public async Task<int> FillMissingAsync(CancellationToken cancellationToken = default)
    {
        // One look at a time: the background schedule and ems-demo load can overlap.
        if (!await _running.WaitAsync(TimeSpan.Zero, cancellationToken))
        {
            return 0;
        }

        try
        {
            return await FillAsync(cancellationToken);
        }
        finally
        {
            _running.Release();
        }
    }

    public void Dispose() => _running.Dispose();

    private async Task<int> FillAsync(CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        List<Organization> waiting =
        [
            .. await db.Hotels.Where(hotel => hotel.Website != null && hotel.DetectedIconId == null && hotel.CustomIconId == null).ToListAsync(cancellationToken),
            .. await db.Investors.Where(investor => investor.Website != null && investor.DetectedIconId == null && investor.CustomIconId == null).ToListAsync(cancellationToken),
            .. await db.Presenters.Where(presenter => presenter.Website != null && presenter.DetectedIconId == null && presenter.CustomIconId == null).ToListAsync(cancellationToken),
        ];

        var now = clock.GetUtcNow().UtcDateTime;
        var websites = waiting
            .Select(organization => organization.Website!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(website => !_misses.TryGetValue(website, out var missed) || now - missed > AskAgainAfter)
            .ToList();
        if (websites.Count == 0)
        {
            return 0;
        }

        // A few websites at a time, through a finder of our own: it's a typed HttpClient, made for one piece of work.
        using var scope = scopes.CreateScope();
        var finder = scope.ServiceProvider.GetRequiredService<IWebsiteIconFinder>();
        var found = new ConcurrentDictionary<string, FoundIcon>(StringComparer.OrdinalIgnoreCase);
        await Parallel.ForEachAsync(websites, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken }, async (website, token) =>
        {
            if (await FindAsync(finder, website, token) is { } icon)
            {
                found[website] = icon;
            }
            else
            {
                _misses[website] = now;
            }
        });

        // Each one gets its own copy, the way saving the form would have made it.
        var filled = 0;
        foreach (var organization in waiting)
        {
            if (found.TryGetValue(organization.Website!, out var icon)
                && UnitOfWork.Apply(() => CompanyIcon.Create(icon.Content, icon.Source, now)) is { IsSuccess: true } created)
            {
                db.CompanyIcons.Add(created.Value);
                organization.UseDetectedIcon(created.Value);
                filled++;
            }
        }

        if (filled == 0)
        {
            return 0;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone saved one of them meanwhile. The next look picks up whatever is still missing.
            LogEditedMeanwhile(logger);
            return 0;
        }

        notifier.Publish(DataArea.Hotels | DataArea.Participants);
        LogFilled(logger, filled, websites.Count);
        return filled;
    }

    // A website that's down or slow is just a website without an icon for now.
    private async Task<FoundIcon?> FindAsync(IWebsiteIconFinder finder, string website, CancellationToken cancellationToken)
    {
        try
        {
            return await finder.FindAsync(new Uri(website), cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            LogMissed(logger, website, exception.Message);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Found icons for {Filled} hotels and companies, from {Websites} websites that had none yet.")]
    private static partial void LogFilled(ILogger logger, int filled, int websites);

    [LoggerMessage(Level = LogLevel.Information, Message = "Couldn't reach {Website} for its icon: {Reason}")]
    private static partial void LogMissed(ILogger logger, string website, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "A hotel or company changed while its icon was being fetched; trying again later.")]
    private static partial void LogEditedMeanwhile(ILogger logger);
}
