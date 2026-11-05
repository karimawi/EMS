using Ems.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence;

/// <summary>Adapts EF Core's context factory to the application's unit-of-work abstraction.</summary>
internal sealed class EmsDbContextFactory(IDbContextFactory<EmsDbContext> factory) : IEmsDbContextFactory
{
    public async Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
        await factory.CreateDbContextAsync(cancellationToken);
}
