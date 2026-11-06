using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Sectors;

public interface ISectorService
{
    Task<IReadOnlyList<SectorSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SectorUsage>> ListUsageAsync(CancellationToken cancellationToken = default);

    Task<Result<int>> CreateAsync(SectorInput input, CancellationToken cancellationToken = default);

    /// <summary>Renames a sector, and changes its icon if the input picks one.</summary>
    Task<Result> UpdateAsync(int sectorId, SectorInput input, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(int sectorId, CancellationToken cancellationToken = default);
}

internal sealed class SectorService(
    IEmsDbContextFactory dbFactory,
    IValidator<SectorInput> validator,
    IChangeNotifier notifier,
    ILogger<SectorService> logger) : ISectorService
{
    public async Task<IReadOnlyList<SectorSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.Sectors
            .OrderBy(sector => sector.Name)
            .Select(sector => new SectorSummary(sector.Id, sector.Name, sector.Icon))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SectorUsage>> ListUsageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.Sectors
            .OrderBy(sector => sector.Name)
            .Select(sector => new SectorUsage(
                sector.Id,
                sector.Name,
                sector.Icon,
                db.Investors.Count(investor => investor.Availability.Any(window => window.SectorId == sector.Id)),
                db.Presenters.Count(presenter => presenter.Availability.Any(window => window.SectorId == sector.Id)),
                db.Reservations.Count(reservation => reservation.SectorId == sector.Id && reservation.Status == ReservationStatus.Confirmed)))
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<int>> CreateAsync(SectorInput input, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var sector = new Sector(input.Name, input.Icon ?? SectorIconSuggestions.Suggest(input.Name));
        if (await db.Sectors.AnyAsync(existing => existing.Name == sector.Name, cancellationToken))
        {
            return Error.Conflict($"The sector \"{sector.Name}\" already exists.");
        }

        db.Sectors.Add(sector);
        return await SaveAsync(db, () => sector.Id, cancellationToken);
    }

    public async Task<Result> UpdateAsync(int sectorId, SectorInput input, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var sector = await db.Sectors.FindAsync([sectorId], cancellationToken);
        if (sector is null)
        {
            return Error.NotFound("The sector");
        }

        sector.Rename(input.Name);
        if (input.Icon is { } icon)
        {
            sector.ChangeIcon(icon);
        }

        if (await db.Sectors.AnyAsync(other => other.Id != sectorId && other.Name == sector.Name, cancellationToken))
        {
            return Error.Conflict($"The sector \"{sector.Name}\" already exists.");
        }

        return await SaveAsync(db, () => sectorId, cancellationToken);
    }

    public async Task<Result> DeleteAsync(int sectorId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var sector = await db.Sectors.FindAsync([sectorId], cancellationToken);
        if (sector is null)
        {
            return Error.NotFound("The sector");
        }

        var inUse = await db.Investors.AnyAsync(investor => investor.Availability.Any(window => window.SectorId == sectorId), cancellationToken)
            || await db.Presenters.AnyAsync(presenter => presenter.Availability.Any(window => window.SectorId == sectorId), cancellationToken)
            || await db.Reservations.AnyAsync(reservation => reservation.SectorId == sectorId, cancellationToken);
        if (inUse)
        {
            return Error.Conflict($"\"{sector.Name}\" is used by participants or meetings, so it cannot be deleted. Rename it instead.");
        }

        db.Sectors.Remove(sector);
        return await SaveAsync(db, () => sectorId, cancellationToken);
    }

    private async Task<Result<int>> SaveAsync(IEmsDbContext db, Func<int> id, CancellationToken cancellationToken)
    {
        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (!saved.IsSuccess)
        {
            return saved.Error;
        }

        notifier.Publish(DataArea.Sectors);
        return id();
    }
}
