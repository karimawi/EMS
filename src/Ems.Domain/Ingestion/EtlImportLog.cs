using Ems.Domain.Common;

namespace Ems.Domain.Ingestion;

/// <summary>What the SSIS hotel import did with one row of a CSV file.</summary>
public enum EtlImportStatus
{
    /// <summary>A new hotel went in.</summary>
    Inserted,

    /// <summary>A hotel with that name was already there, so the row was left out.</summary>
    Skipped,

    /// <summary>The row had no hotel name or no city.</summary>
    Rejected,
}

/// <summary>
/// One line of the SSIS import's audit trail, in <c>dbo.ETL_ImportLogs</c>. The package writes these as it loads each
/// file. The app only reads them, for the ingestion history on the Hotels page.
/// </summary>
public sealed class EtlImportLog : Entity
{
    public const int FileNameMaxLength = 260;
    public const string TableName = "ETL_ImportLogs";

    private EtlImportLog()
    {
    }

    public EtlImportLog(string fileName, string? hotelName, DateTime processedAtUtc, EtlImportStatus status)
    {
        FileName = fileName;
        HotelNameInserted = hotelName;
        ProcessedAt = processedAtUtc;
        Status = status;
    }

    public string FileName { get; private set; } = string.Empty;

    /// <summary>The hotel name as the file had it, after trimming. Empty or missing on a rejected row.</summary>
    public string? HotelNameInserted { get; private set; }

    /// <summary>When SSIS processed the row, in UTC.</summary>
    public DateTime ProcessedAt { get; private set; }

    public EtlImportStatus Status { get; private set; }
}
