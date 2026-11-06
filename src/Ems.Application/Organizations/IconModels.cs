namespace Ems.Application.Organizations;

/// <summary>An icon ready to show: the bytes and their media type.</summary>
public sealed record IconImage(byte[] Content, string ContentType)
{
    /// <summary>The image as a data: URL, which is handy for a preview before anything is saved.</summary>
    public string ToDataUrl() => $"data:{ContentType};base64,{Convert.ToBase64String(Content)}";
}

/// <summary>An icon we found on a website that hasn't been saved anywhere yet.</summary>
public sealed record DetectedIcon(IconImage Image, Uri Source);

/// <summary>
/// What an organization has saved for its website and icons, so an editor can show the icons without sending the
/// images back and forth.
/// </summary>
/// <param name="Website">The website we have on file.</param>
/// <param name="DetectedIconId">The icon we found on that website, if any.</param>
/// <param name="DetectedIconSource">The address we found that icon at.</param>
/// <param name="CustomIconId">The icon somebody uploaded, if any.</param>
public sealed record SavedIcons(string? Website, Guid? DetectedIconId, string? DetectedIconSource, Guid? CustomIconId)
{
    public static SavedIcons None { get; } = new(null, null, null, null);
}

/// <summary>The icon side of a hotel or participant form: the website, and what the user did about the icon.</summary>
public interface IIconForm
{
    string? Website { get; }

    /// <summary>An icon the user uploaded in this form. It replaces any icon they uploaded before.</summary>
    IconImage? UploadedIcon { get; set; }

    /// <summary>Set when the user hits Reset: drop their own icon and go back to the one from the website.</summary>
    bool UseDetectedIcon { get; set; }
}
