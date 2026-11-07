using System.Diagnostics.CodeAnalysis;
using Ems.Domain.Hotels;
using Ems.Domain.Ingestion;
using Ems.Domain.Organizations;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Ems.Application.Abstractions;

/// <summary>The unit of work the use cases run against. The EF Core context in Infrastructure implements it.</summary>
public interface IEmsDbContext : IAsyncDisposable
{
    DbSet<Hotel> Hotels { get; }

    DbSet<ConferenceRoom> ConferenceRooms { get; }

    DbSet<RoomSlot> RoomSlots { get; }

    DbSet<Sector> Sectors { get; }

    DbSet<Investor> Investors { get; }

    DbSet<Presenter> Presenters { get; }

    DbSet<CompanyIcon> CompanyIcons { get; }

    DbSet<Reservation> Reservations { get; }

    DbSet<EtlImportLog> EtlImportLogs { get; }

    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Mirrors DbContext.Set<TEntity>() so the EF context implements it as is.")]
    DbSet<TEntity> Set<TEntity>()
        where TEntity : class;

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
