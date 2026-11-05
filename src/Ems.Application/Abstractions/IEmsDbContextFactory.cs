namespace Ems.Application.Abstractions;

/// <summary>
/// Creates one short-lived unit of work per operation. Blazor Server keeps a DI scope alive for the whole circuit,
/// so a scoped context would grow stale and be shared by concurrent event handlers; a factory avoids both.
/// </summary>
public interface IEmsDbContextFactory
{
    Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default);
}
