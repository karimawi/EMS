namespace Ems.Application.Abstractions;

/// <summary>
/// Hands out a fresh, short-lived unit of work for each operation. Blazor Server keeps one DI scope alive for the
/// whole circuit, so a scoped context would go stale and end up shared between event handlers running at the same
/// time. A factory sidesteps both problems.
/// </summary>
public interface IEmsDbContextFactory
{
    Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default);
}
