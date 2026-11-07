using Ems.Domain.Common;
using Ems.Domain.Scheduling;
using static Ems.Domain.Tests.Clock;

namespace Ems.Domain.Tests.Scheduling;

public sealed class TimeRangeTests
{
    private static readonly DateOnly Saturday = new(2026, 11, 7);
    private static readonly DateOnly Sunday = new(2026, 11, 8);

    [Fact]
    public void Ranges_on_different_days_never_overlap_or_contain_each_other()
    {
        var saturday = Between(13, 16).On(Saturday);
        var sunday = Hour(14).On(Sunday);

        Assert.False(saturday.Overlaps(sunday));
        Assert.False(saturday.Contains(sunday));
        Assert.Null(saturday.Intersect(sunday));
        Assert.True(saturday.Contains(Hour(14).On(Saturday)));
    }

    [Fact]
    public void Merges_day_by_day_and_sorts_by_day_then_time()
    {
        var merged = TimeRange.Merge([Between(9, 11).On(Sunday), Between(13, 14).On(Saturday), Between(10, 12).On(Sunday), Between(12, 13).On(Saturday)]);

        Assert.Equal([Between(12, 14).On(Saturday), Between(9, 12).On(Sunday)], merged);
    }

    [Fact]
    public void Splitting_keeps_the_day()
    {
        Assert.All(Between(13, 16).On(Sunday).Split(MeetingPolicy.Duration), hour => Assert.Equal(Sunday, hour.Day));
    }

    [Fact]
    public void Rejects_an_end_that_is_not_after_the_start()
    {
        Assert.Throws<DomainException>(() => new TimeRange(At(14), At(14)));
        Assert.Throws<DomainException>(() => new TimeRange(At(14), At(13)));
    }

    [Fact]
    public void Rejects_times_that_are_not_whole_minutes()
    {
        Assert.Throws<DomainException>(() => new TimeRange(new TimeOnly(9, 0, 30), At(10)));
    }

    [Fact]
    public void StartingAt_builds_a_range_of_the_given_length()
    {
        var range = TimeRange.StartingAt(At(13, 30), TimeSpan.FromHours(1));

        Assert.Equal(new TimeRange(At(13, 30), At(14, 30)), range);
        Assert.Equal(TimeSpan.FromHours(1), range.Duration);
    }

    [Fact]
    public void StartingAt_refuses_to_run_past_midnight()
    {
        Assert.Throws<DomainException>(() => TimeRange.StartingAt(At(23, 30), TimeSpan.FromHours(1)));
    }

    [Fact]
    public void Back_to_back_ranges_touch_but_do_not_overlap()
    {
        Assert.False(Between(13, 14).Overlaps(Between(14, 15)));
        Assert.False(Between(14, 15).Overlaps(Between(13, 14)));
    }

    [Theory]
    [InlineData(13, 0, true)]
    [InlineData(13, 30, true)]
    [InlineData(12, 30, true)]
    [InlineData(14, 0, false)]
    [InlineData(12, 0, false)]
    public void Overlaps_detects_any_shared_minute(int startHour, int startMinute, bool expected)
    {
        Assert.Equal(expected, Between(13, 14).Overlaps(Hour(startHour, startMinute)));
    }

    [Fact]
    public void Contains_includes_ranges_that_share_an_edge()
    {
        var window = Between(13, 16);

        Assert.True(window.Contains(Hour(13)));
        Assert.True(window.Contains(Hour(15)));
        Assert.False(window.Contains(Hour(15, 30)));
        Assert.False(window.Contains(Hour(12, 30)));
    }

    [Fact]
    public void Split_cuts_back_to_back_blocks_and_drops_the_remainder()
    {
        var blocks = new TimeRange(At(13), At(16, 30)).Split(TimeSpan.FromHours(1));

        Assert.Equal([Hour(13), Hour(14), Hour(15)], blocks);
    }

    [Fact]
    public void Merge_unions_overlapping_and_touching_ranges()
    {
        var merged = TimeRange.Merge([Between(15, 17), Between(10, 12), Between(11, 13), Between(13, 14)]);

        Assert.Equal([Between(10, 14), Between(15, 17)], merged);
    }

    [Fact]
    public void Formats_as_twelve_hour_clock_times()
    {
        Assert.Equal("1:00 PM – 2:30 PM", new TimeRange(At(13), At(14, 30)).ToString());
    }
}
