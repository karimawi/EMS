using Microsoft.Extensions.Options;

namespace Ems.Application.Invites;

/// <summary>
/// Puts the event's times of day on a real day in a real time zone, which calendar invites need. Everything else in
/// the app only deals in times of day.
/// </summary>
public sealed class EventCalendar(IOptions<EventOptions> options, TimeProvider clock)
{
    private readonly Lazy<TimeZoneInfo> _zone = new(() => FindZone(options.Value.TimeZone));

    public EventOptions Options => options.Value;

    public TimeZoneInfo Zone => _zone.Value;

    /// <summary>The configured day, or today where the event is when none is set.</summary>
    public DateOnly Day => Options.Date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);

    /// <summary>The time of day where the event is, right now.</summary>
    public TimeOnly Now => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);

    public DateTime ToUtc(TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(Day.ToDateTime(time), Zone);

    // Windows without ICU only knows zones by their Windows names, so try that before settling for UTC.
    private static TimeZoneInfo FindZone(string id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
        || (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId) && TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone))
            ? zone
            : TimeZoneInfo.Utc;
}
