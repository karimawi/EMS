namespace Ems.Web.Services;

/// <summary>Where the SSRS report is deployed; bound from the "Reporting" configuration section.</summary>
public sealed class ReportingOptions
{
    public const string SectionName = "Reporting";

    /// <summary>The Report Server web service URL, for example <c>http://localhost/ReportServer</c>.</summary>
    public string? ReportServerUrl { get; init; }

    public string MeetingSchedulePath { get; init; } = "/EMS/MeetingSchedule";

    public bool IsConfigured => Uri.TryCreate(ReportServerUrl, UriKind.Absolute, out _);

    /// <summary>The SSRS URL-access address of the meeting schedule, filtered like the in-app report.</summary>
    /// <param name="hotelId">Only this hotel's meetings; all hotels when <see langword="null"/>.</param>
    /// <param name="sectorId">Only this sector's meetings; all sectors when <see langword="null"/>.</param>
    /// <param name="format">An SSRS rendering extension such as <c>PDF</c> or <c>EXCELOPENXML</c>; HTML when omitted.</param>
    public Uri? MeetingScheduleUrl(int? hotelId, int? sectorId, string? format = null)
    {
        if (!IsConfigured)
        {
            return null;
        }

        string[] arguments =
        [
            Uri.EscapeDataString(MeetingSchedulePath),
            "rs:Command=Render",
            "rc:Parameters=Collapsed",
            hotelId is { } hotel ? $"HotelId={hotel}" : "HotelId:isnull=true",
            sectorId is { } sector ? $"SectorId={sector}" : "SectorId:isnull=true",
            .. format is null ? Array.Empty<string>() : [$"rs:Format={format}"],
        ];
        return new Uri($"{ReportServerUrl!.TrimEnd('/')}?{string.Join('&', arguments)}");
    }
}
