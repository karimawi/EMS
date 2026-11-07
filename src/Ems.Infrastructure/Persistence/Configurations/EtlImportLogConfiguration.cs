using Ems.Domain.Hotels;
using Ems.Domain.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

/// <summary>
/// The SSIS package writes to this table with plain INSERTs, so it keeps the names the package uses and nothing it
/// would have to know about, like a concurrency stamp.
/// </summary>
internal sealed class EtlImportLogConfiguration : IEntityTypeConfiguration<EtlImportLog>
{
    private static readonly string AllStatuses = string.Join(", ", Enum.GetNames<EtlImportStatus>().Select(name => $"'{name}'"));

    public void Configure(EntityTypeBuilder<EtlImportLog> builder)
    {
        builder.ToTable(EtlImportLog.TableName, table => table.HasCheckConstraint("CK_ETL_ImportLogs_Status", $"[Status] IN ({AllStatuses})"));

        builder.Property(log => log.FileName).HasMaxLength(EtlImportLog.FileNameMaxLength).IsRequired();
        builder.Property(log => log.HotelNameInserted).HasMaxLength(Hotel.NameMaxLength);
        builder.Property(log => log.Status).HasMaxLength(20);

        // The history reads the latest rows first.
        builder.HasIndex(log => log.ProcessedAt).IsDescending();
    }
}
