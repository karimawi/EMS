using Ems.Domain.Common;

namespace Ems.Domain.Ingestion;

/// <summary>What an SSIS import did with one row of a CSV file.</summary>
public enum EtlImportStatus
{
    /// <summary>A new hotel went in, or a participant's hours were added (registering them if they were new).</summary>
    Inserted,

    /// <summary>Nothing new: the hotel was already there, or the participant already had those hours.</summary>
    Skipped,

    /// <summary>The row broke a rule, like a missing name or a sector that doesn't exist. The detail says which.</summary>
    Rejected,
}

/// <summary>What kind of record a row of an import file describes.</summary>
public enum EtlRecordType
{
    Hotel,

    Investor,

    Presenter,

    /// <summary>A participant row whose role couldn't be read, so it's neither an investor nor a presenter.</summary>
    Participant,
}

/// <summary>
/// One line of the SSIS imports' audit trail, in <c>dbo.ETL_ImportLogs</c>. The packages write these as they load each
/// file. The app only reads them, for the ingestion history on the Hotels, Investors and Presenters pages.
/// </summary>
public sealed class EtlImportLog : Entity
{
    public const int FileNameMaxLength = 260;
    public const int DetailMaxLength = 400;
    public const string TableName = "ETL_ImportLogs";

    private EtlImportLog()
    {
    }

    /// <summary>A row of the hotel import.</summary>
    public EtlImportLog(string fileName, string? hotelName, DateTime processedAtUtc, EtlImportStatus status)
    {
        FileName = fileName;
        HotelNameInserted = hotelName;
        ProcessedAt = processedAtUtc;
        Status = status;
        RecordType = EtlRecordType.Hotel;
    }

    /// <summary>A row of the investor and presenter import.</summary>
    public EtlImportLog(
        string fileName, EtlRecordType recordType, string? participantName, DateTime processedAtUtc, EtlImportStatus status, string? detail)
    {
        FileName = fileName;
        RecordType = recordType;
        ParticipantNameInserted = participantName;
        ProcessedAt = processedAtUtc;
        Status = status;
        Detail = detail;
    }

    public string FileName { get; private set; } = string.Empty;

    /// <summary>The hotel name as the file had it, after trimming. Empty or missing on a rejected row, and on participant rows.</summary>
    public string? HotelNameInserted { get; private set; }

    /// <summary>The investor or presenter the row was about, after trimming. Missing on hotel rows.</summary>
    public string? ParticipantNameInserted { get; private set; }

    /// <summary>Which import wrote the row, and for participants, which role.</summary>
    public EtlRecordType RecordType { get; private set; }

    /// <summary>For participant rows: the hours that were added, or why the row was rejected.</summary>
    public string? Detail { get; private set; }

    /// <summary>When SSIS processed the row, in UTC.</summary>
    public DateTime ProcessedAt { get; private set; }

    public EtlImportStatus Status { get; private set; }

    /// <summary>The name the row was about, whichever import wrote it.</summary>
    public string? RecordName => RecordType == EtlRecordType.Hotel ? HotelNameInserted : ParticipantNameInserted;
}
