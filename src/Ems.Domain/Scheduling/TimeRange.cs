using Ems.Domain.Common;

namespace Ems.Domain.Scheduling;

/// <summary>
/// A half-open range of clock time, <c>[Start, End)</c>, within a single day and to the minute.
/// </summary>
/// <remarks>
/// Half-open means back-to-back ranges like 1-2 PM and 2-3 PM touch without overlapping, which is exactly how
/// consecutive meeting slots should behave.
/// </remarks>
public readonly record struct TimeRange
{
    public TimeRange(TimeOnly start, TimeOnly end)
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

        Start = start;
        End = end;
    }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public TimeSpan Duration => End - Start;

    /// <summary>The range that starts at <paramref name="start"/> and lasts <paramref name="duration"/>.</summary>
    /// <exception cref="DomainException">The range would run past midnight.</exception>
    public static TimeRange StartingAt(TimeOnly start, TimeSpan duration)
    {
        var end = start.Add(duration, out var wrappedDays);
        return wrappedDays == 0
            ? new TimeRange(start, end)
            : throw new DomainException(
                $"A {duration.TotalMinutes:0}-minute range starting at {start.ToDisplayString()} would run past midnight.");
    }

    /// <summary>Combines overlapping or touching ranges into as few separate ranges as possible, sorted by start.</summary>
    public static IReadOnlyList<TimeRange> Merge(IEnumerable<TimeRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        var merged = new List<TimeRange>();
        foreach (var range in ranges.OrderBy(r => r.Start))
        {
            if (merged.Count > 0 && range.Start <= merged[^1].End)
            {
                var last = merged[^1];
                merged[^1] = new TimeRange(last.Start, range.End > last.End ? range.End : last.End);
            }
            else
            {
                merged.Add(range);
            }
        }

        return merged;
    }

    public bool Contains(TimeRange other) => Start <= other.Start && other.End <= End;

    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;

    /// <summary>The part both ranges cover, or <see langword="null"/> if they don't overlap.</summary>
    public TimeRange? Intersect(TimeRange other) =>
        Overlaps(other) ? new TimeRange(Start > other.Start ? Start : other.Start, End < other.End ? End : other.End) : null;

    /// <summary>Chops the range into back-to-back blocks of <paramref name="length"/>. A shorter leftover at the end is dropped.</summary>
    public IEnumerable<TimeRange> Split(TimeSpan length)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(length, TimeSpan.Zero);
        return Blocks(Start, End, length);

        static IEnumerable<TimeRange> Blocks(TimeOnly start, TimeOnly end, TimeSpan length)
        {
            for (var cursor = start; end - cursor >= length; cursor = cursor.Add(length))
            {
                yield return new TimeRange(cursor, cursor.Add(length));
            }
        }
    }

    public override string ToString() => $"{Start.ToDisplayString()} – {End.ToDisplayString()}";

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;
}
