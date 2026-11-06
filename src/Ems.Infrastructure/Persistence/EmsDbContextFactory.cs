using Ems.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence;

/// <summary>Wraps EF Core's context factory so it fits the application's unit-of-work interface.</summary>
internal sealed class EmsDbContextFactory(IDbContextFactory<EmsDbContext> factory) : IEmsDbContextFactory
{
    public async Task<IEmsDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
        await factory.CreateDbContextAsync(cancellationToken);
}
