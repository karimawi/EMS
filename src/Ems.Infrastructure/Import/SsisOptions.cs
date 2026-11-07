namespace Ems.Infrastructure.Import;

/// <summary>Where the SSIS imports look for files.</summary>
public sealed class SsisOptions
{
    public const string SectionName = "Ssis";

    /// <summary>
    /// The hotel package's SourceFolder, as this server reaches it: a local folder or a share. On Windows it defaults to
    /// the package's own default, <c>C:\EMS\Import\Hotels</c>; elsewhere the hotel dropzone stays off until it's set.
    /// </summary>
    public string? WatchFolder { get; set; }

    /// <summary>
    /// The participant package's SourceFolder. On Windows it defaults to <c>C:\EMS\Import\Participants</c>; elsewhere
    /// the investor and presenter dropzone stays off until it's set.
    /// </summary>
    public string? ParticipantWatchFolder { get; set; }
}
