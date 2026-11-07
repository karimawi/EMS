namespace Ems.Infrastructure.Import;

/// <summary>Where the SSIS hotel import looks for files.</summary>
public sealed class SsisOptions
{
    public const string SectionName = "Ssis";

    /// <summary>
    /// The package's SourceFolder, as this server reaches it: a local folder or a share. On Windows it defaults to the
    /// package's own default, <c>C:\EMS\Import\Hotels</c>; elsewhere the dropzone stays off until it's set.
    /// </summary>
    public string? WatchFolder { get; set; }
}
