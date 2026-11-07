using Ems.Domain.Common;

namespace Ems.Domain.Scheduling;

/// <summary>
/// A half-open stretch of clock time, <c>[Start, End)</c>, on one day of the event and to the minute.
/// </summary>
/// <remarks>
/// Half-open means back-to-back ranges like 1-2 PM and 2-3 PM touch without overlapping, which is exactly how
/// consecutive meeting slots should behave. Ranges on different days never overlap, contain or touch each other, so
/// every rule built on these (who's free, which window covers a meeting, what's back to back) works day by day without
/// having to say so. A range made without a day sits on <see cref="DateOnly.MinValue"/>, which is fine for rules that
/// only ever compare ranges of the same day, like the tests of a single day's rules.
/// </remarks>
public readonly record struct TimeRange : IComparable<TimeRange>
{
    public TimeRange(TimeOnly start, TimeOnly end)
        : this(default, start, end)
    {
    }

    public TimeRange(DateOnly day, TimeOnly start, TimeOnly end)
    {
        if (!IsWholeMinute(start) || !IsWholeMinute(end))
        {
            throw new DomainException("Times must be whole minutes.");
        }

        if (end <= start)
        {
            throw new DomainException(
                $"The end time ({end.ToDisplayString()}) must be later than the start time ({start.ToDisplayString()}).");
        }

        Day = day;
        Start = start;
        End = end;
    }

    /// <summary>The day of the event this range is on.</summary>
    public DateOnly Day { get; }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public TimeSpan Duration => End - Start;

    /// <summary>The range that starts at <paramref name="start"/> and lasts <paramref name="duration"/>.</summary>
    /// <exception cref="DomainException">The range would run past midnight.</exception>
    public static TimeRange StartingAt(TimeOnly start, TimeSpan duration) => StartingAt(default, start, duration);

    /// <inheritdoc cref="StartingAt(TimeOnly, TimeSpan)"/>
    public static TimeRange StartingAt(DateOnly day, TimeOnly start, TimeSpan duration)
    {
        var end = start.Add(duration, out var wrappedDays);
        return wrappedDays == 0
            ? new TimeRange(day, start, end)
            : throw new DomainException(
                $"A {duration.TotalMinutes:0}-minute range starting at {start.ToDisplayString()} would run past midnight.");
    }

    /// <summary>
    /// Combines overlapping or touching ranges into as few separate ranges as possible, day by day, sorted by day and
    /// start.
    /// </summary>
    public static IReadOnlyList<TimeRange> Merge(IEnumerable<TimeRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var merged = new List<TimeRange>();
        foreach (var range in ranges.Order())
        {
            if (merged.Count > 0 && merged[^1].Day == range.Day && range.Start <= merged[^1].End)
            {
                var last = merged[^1];
                merged[^1] = new TimeRange(last.Day, last.Start, range.End > last.End ? range.End : last.End);
            }
            else
            {
                merged.Add(range);
            }
        }

        return merged;
    }

    public bool Contains(TimeRange other) => Day == other.Day && Start <= other.Start && other.End <= End;

    public bool Overlaps(TimeRange other) => Day == other.Day && Start < other.End && other.Start < End;

    /// <summary>The part both ranges cover, or <see langword="null"/> if they don't overlap.</summary>
    public TimeRange? Intersect(TimeRange other) =>
        Overlaps(other) ? new TimeRange(Day, Start > other.Start ? Start : other.Start, End < other.End ? End : other.End) : null;

    /// <summary>Chops the range into back-to-back blocks of <paramref name="length"/>. A shorter leftover at the end is dropped.</summary>
    public IEnumerable<TimeRange> Split(TimeSpan length)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(length, TimeSpan.Zero);
        return Blocks(Day, Start, End, length);

        static IEnumerable<TimeRange> Blocks(DateOnly day, TimeOnly start, TimeOnly end, TimeSpan length)
        {
            for (var cursor = start; end - cursor >= length; cursor = cursor.Add(length))
            {
                yield return new TimeRange(day, cursor, cursor.Add(length));
            }
        }
    }

    /// <summary>The same times on another day.</summary>
    public TimeRange On(DateOnly day) => new(day, Start, End);

    /// <summary>Earlier days first, then earlier starts, then shorter ranges.</summary>
    public int CompareTo(TimeRange other)
    {
        var byDay = Day.CompareTo(other.Day);
        if (byDay != 0)
        {
            return byDay;
        }

        var byStart = Start.CompareTo(other.Start);
        return byStart != 0 ? byStart : End.CompareTo(other.End);
    }

    public static bool operator <(TimeRange left, TimeRange right) => left.CompareTo(right) < 0;

    public static bool operator >(TimeRange left, TimeRange right) => left.CompareTo(right) > 0;

    public static bool operator <=(TimeRange left, TimeRange right) => left.CompareTo(right) <= 0;

    public static bool operator >=(TimeRange left, TimeRange right) => left.CompareTo(right) >= 0;

    /// <summary>The times only, like "1:00 PM – 2:00 PM". Screens show the day separately where it matters.</summary>
    public override string ToString() => $"{Start.ToDisplayString()} – {End.ToDisplayString()}";

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;
}
