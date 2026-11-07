using Ems.Domain.Hotels;
using Ems.Domain.Ingestion;
using Ems.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

/// <summary>
/// The SSIS packages write to this table with plain INSERTs, so it keeps the names the packages use and nothing they
/// would have to know about, like a concurrency stamp. The hotel package doesn't set the record type, so it defaults to
/// Hotel.
/// </summary>
internal sealed class EtlImportLogConfiguration : IEntityTypeConfiguration<EtlImportLog>
{
    private static readonly string AllStatuses = string.Join(", ", Enum.GetNames<EtlImportStatus>().Select(name => $"'{name}'"));
    private static readonly string AllRecordTypes = string.Join(", ", Enum.GetNames<EtlRecordType>().Select(name => $"'{name}'"));

    public void Configure(EntityTypeBuilder<EtlImportLog> builder)
    {
        builder.ToTable(EtlImportLog.TableName, table =>
        {
            table.HasCheckConstraint("CK_ETL_ImportLogs_Status", $"[Status] IN ({AllStatuses})");
            table.HasCheckConstraint("CK_ETL_ImportLogs_RecordType", $"[RecordType] IN ({AllRecordTypes})");
        });

        builder.Property(log => log.FileName).HasMaxLength(EtlImportLog.FileNameMaxLength).IsRequired();
        builder.Property(log => log.HotelNameInserted).HasMaxLength(Hotel.NameMaxLength);
        builder.Property(log => log.ParticipantNameInserted).HasMaxLength(Participant.NameMaxLength);
        builder.Property(log => log.Detail).HasMaxLength(EtlImportLog.DetailMaxLength);
        builder.Property(log => log.Status).HasMaxLength(20);
        builder.Property(log => log.RecordType).HasMaxLength(20).HasDefaultValue(EtlRecordType.Hotel).HasSentinel((EtlRecordType)(-1));
        builder.Ignore(log => log.RecordName);

        // The history reads the latest rows of one import first.
        builder.HasIndex(log => log.ProcessedAt).IsDescending();
        builder.HasIndex(log => new { log.RecordType, log.ProcessedAt }).IsDescending(false, true);
    }
}
