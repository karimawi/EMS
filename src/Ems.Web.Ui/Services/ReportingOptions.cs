namespace Ems.Web.Services;

/// <summary>Where the SSRS report lives, from the "Reporting" section of the configuration.</summary>
public sealed class ReportingOptions
{
    public const string SectionName = "Reporting";

    /// <summary>The Report Server web service URL, like <c>http://localhost/ReportServer</c>.</summary>
    public string? ReportServerUrl { get; init; }

    public string MeetingSchedulePath { get; init; } = "/EMS/MeetingSchedule";

    public bool IsConfigured => Uri.TryCreate(ReportServerUrl, UriKind.Absolute, out _);

    /// <summary>The SSRS URL-access link to the meeting schedule, with the same filters as the in-app report.</summary>
    /// <param name="hotelId">Just this hotel's meetings, or every hotel if it's <see langword="null"/>.</param>
    /// <param name="sectorId">Just this sector's meetings, or every sector if it's <see langword="null"/>.</param>
    /// <param name="day">Just this day's meetings, or every day if it's <see langword="null"/>.</param>
    /// <param name="format">An SSRS rendering format like <c>PDF</c> or <c>EXCELOPENXML</c>. Leave it out for HTML.</param>
    public Uri? MeetingScheduleUrl(int? hotelId, int? sectorId, DateOnly? day = null, string? format = null)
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
            day is { } date ? $"MeetingDate={date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}" : "MeetingDate:isnull=true",
            .. format is null ? Array.Empty<string>() : [$"rs:Format={format}"],
        ];
        return new Uri($"{ReportServerUrl!.TrimEnd('/')}?{string.Join('&', arguments)}");
    }
}
