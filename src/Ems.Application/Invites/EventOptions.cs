namespace Ems.Application.Invites;

/// <summary>When and where the event happens, from the "Event" section of the configuration.</summary>
public sealed class EventOptions
{
    public const string SectionName = "Event";

    /// <summary>What calendar invites call the event.</summary>
    public string Name { get; init; } = "EFG Holding investor meetings";

    /// <summary>
    /// The first day of the event. Leave it out and it starts today. New room slots and participant hours start out on
    /// it, and the sample data is laid out from it.
    /// </summary>
    public DateOnly? Date { get; init; }

    /// <summary>The IANA time zone the meeting times are in.</summary>
    public string TimeZone { get; init; } = "Africa/Cairo";

    /// <summary>The calling code for local mobile numbers (ones starting with a single 0) in WhatsApp links.</summary>
    public string CountryCode { get; init; } = "20";
}
