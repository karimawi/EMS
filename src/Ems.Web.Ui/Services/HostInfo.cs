namespace Ems.Web.Services;

/// <summary>What the pages need to know about the app running them: the server app, or the browser demo.</summary>
public sealed class HostInfo
{
    /// <summary>
    /// True in the browser demo. There's no server there: the data lives in the visitor's browser, and the few features
    /// that need a server (finding logos on websites, calendar file links, SSIS and SSRS) work differently or not at all.
    /// </summary>
    public bool IsBrowserDemo { get; init; }

    /// <summary>A component shown above every page, like the demo's notice. Null for none.</summary>
    public Type? Banner { get; init; }
}
