using Ems.Application.Abstractions;
using Ems.Domain.Hotels;
using Ems.Domain.Ingestion;
using Ems.Domain.Organizations;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Sectors;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence;

public sealed class EmsDbContext(DbContextOptions<EmsDbContext> options) : DbContext(options), IEmsDbContext
{
    /// <summary>
    /// The collation every text column uses: case-insensitive, accent-sensitive. We set it ourselves rather than take
    /// the server's default, so the unique name indexes treat "Hilton" and "hilton" as one hotel on any SQL Server.
    /// </summary>
    public const string TextCollation = "Latin1_General_100_CI_AS";

    public DbSet<Hotel> Hotels => Set<Hotel>();

    public DbSet<ConferenceRoom> ConferenceRooms => Set<ConferenceRoom>();

    public DbSet<RoomSlot> RoomSlots => Set<RoomSlot>();

    public DbSet<Sector> Sectors => Set<Sector>();

    public DbSet<Investor> Investors => Set<Investor>();

    public DbSet<Presenter> Presenters => Set<Presenter>();

    public DbSet<CompanyIcon> CompanyIcons => Set<CompanyIcon>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<EtlImportLog> EtlImportLogs => Set<EtlImportLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // We only ever deal in whole minutes, so time(0) loses nothing.
        configurationBuilder.Properties<TimeOnly>().HavePrecision(0);

        // Audit timestamps are stored in UTC to the millisecond, and the converter marks them as UTC on the way back.
        configurationBuilder.Properties<DateTime>().HavePrecision(3).HaveConversion<UtcDateTimeConverter>();

        // Store enums by name. It reads better in SQL, SSRS and SSIS, and reordering the enum later can't change old rows.
        configurationBuilder.Properties<ReservationStatus>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<MeetingOutcome>().HaveConversion<string>().HaveMaxLength(16);
        configurationBuilder.Properties<EtlImportStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<EtlRecordType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<SectorIcon>().HaveConversion<string>().HaveMaxLength(32);

        // Compare text the way the domain compares names, which is ignoring case.
        configurationBuilder.Properties<string>().UseCollation(TextCollation);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EmsDbContext).Assembly);
}
