using Ems.Domain.Scheduling;

namespace Ems.Domain.Tests;

/// <summary>Short helpers for times and ranges, so the tests read like the business examples behind them.</summary>
internal static class Clock
{
    public static TimeOnly At(int hour, int minute = 0) => new(hour, minute);

    public static TimeRange Between(int fromHour, int toHour) => new(At(fromHour), At(toHour));

    public static TimeRange Hour(int startHour, int startMinute = 0) =>
        TimeRange.StartingAt(At(startHour, startMinute), MeetingPolicy.Duration);
}
