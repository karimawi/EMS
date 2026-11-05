using Ems.Application.Abstractions;
using Ems.Domain.Hotels;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence;

public sealed class EmsDbContext(DbContextOptions<EmsDbContext> options) : DbContext(options), IEmsDbContext
{
    /// <summary>
    /// The collation of every text column: case-insensitive, accent-sensitive. It is pinned rather than inherited from
    /// the server, so the unique name indexes treat "Hilton" and "hilton" as one hotel on any SQL Server.
    /// </summary>
    public const string TextCollation = "Latin1_General_100_CI_AS";

    public DbSet<Hotel> Hotels => Set<Hotel>();

    public DbSet<ConferenceRoom> ConferenceRooms => Set<ConferenceRoom>();

    public DbSet<RoomSlot> RoomSlots => Set<RoomSlot>();

    public DbSet<Sector> Sectors => Set<Sector>();

    public DbSet<Investor> Investors => Set<Investor>();

    public DbSet<Presenter> Presenters => Set<Presenter>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Clock times map to time(0): the domain works in whole minutes, so nothing is lost.
        configurationBuilder.Properties<TimeOnly>().HavePrecision(0);

        // Audit timestamps are UTC with millisecond precision and come back flagged as UTC.
        configurationBuilder.Properties<DateTime>().HavePrecision(3).HaveConversion<UtcDateTimeConverter>();

        // Enums are stored by name: readable in SQL, SSRS and SSIS, and immune to reordering.
        configurationBuilder.Properties<ReservationStatus>().HaveConversion<string>().HaveMaxLength(16);

        // Text compares the way the domain compares names: ignoring case.
        configurationBuilder.Properties<string>().UseCollation(TextCollation);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EmsDbContext).Assembly);
}
