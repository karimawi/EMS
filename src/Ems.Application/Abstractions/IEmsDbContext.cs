using System.Diagnostics.CodeAnalysis;
using Ems.Domain.Hotels;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Ems.Application.Abstractions;

/// <summary>The unit of work the use cases run against; implemented by the EF Core context in Infrastructure.</summary>
public interface IEmsDbContext : IAsyncDisposable
{
    DbSet<Hotel> Hotels { get; }

    DbSet<ConferenceRoom> ConferenceRooms { get; }

    DbSet<RoomSlot> RoomSlots { get; }

    DbSet<Sector> Sectors { get; }

    DbSet<Investor> Investors { get; }

    DbSet<Presenter> Presenters { get; }

    DbSet<Reservation> Reservations { get; }

    [SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Mirrors DbContext.Set<TEntity>() so the EF context implements it as is.")]
    DbSet<TEntity> Set<TEntity>()
        where TEntity : class;

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity)
        where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
