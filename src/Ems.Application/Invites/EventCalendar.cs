using Ems.Application.Common;
using Microsoft.Extensions.Options;

namespace Ems.Application.Invites;

/// <summary>
/// Knows what day and time it is where the event is, and turns an event day and time into a real moment, which
/// calendar invites need.
/// </summary>
public sealed class EventCalendar(IOptions<EventOptions> options, TimeProvider clock)
{
    private readonly Lazy<TimeZoneInfo> _zone = new(() => FindZone(options.Value.TimeZone));

    public EventOptions Options => options.Value;

    public TimeZoneInfo Zone => _zone.Value;

    /// <summary>Today's date where the event is.</summary>
    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    /// <summary>The time of day where the event is, right now.</summary>
    public TimeOnly Now => TimeOnly.FromDateTime(LocalNow);

    /// <summary>The configured first day of the event, or today when none is set. New slots and hours start out on it.</summary>
    public DateOnly FirstDay => Options.Date ?? Today;

    public DateTime ToUtc(DateOnly day, TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), Zone);

    /// <summary>The country numbers written without a + belong to, from the configured calling code.</summary>
    public string PhoneRegion => PhoneRules.RegionForDialCode(Options.CountryCode);

    /// <summary>A stored phone number the way people read it, like +20 100 123 4567.</summary>
    public string Phone(string? value) => PhoneRules.Display(value, PhoneRegion);

    /// <summary>Whether a stored number is a mobile or a landline.</summary>
    public PhoneKind PhoneKindOf(string? value) => PhoneRules.KindOf(value, PhoneRegion);

    private DateTime LocalNow => TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime;

    // Windows without ICU only knows zones by their Windows names, so try that before settling for UTC.
    private static TimeZoneInfo FindZone(string id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
        || (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId) && TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone))
            ? zone
            : TimeZoneInfo.Utc;
}
