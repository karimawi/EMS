using Ems.Application.Reservations;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;

namespace Ems.Application.Participants;

/// <summary>One person's days at the event on a single page, to print or send: who they are, then each day's meetings in order.</summary>
public sealed record ScheduleSheet(
    ParticipantSummary Person,
    bool IsInvestor,
    IReadOnlyList<SheetSector> Sectors,
    IReadOnlyList<SheetDay> Days)
{
    public IEnumerable<SheetMeeting> Meetings => Days.SelectMany(day => day.Meetings);

    public int MeetingCount => Days.Sum(day => day.Meetings.Count);

    public int HotelCount => Meetings.Select(entry => entry.Meeting.HotelId).Distinct().Count();

    /// <summary>
    /// The days the sheet covers: the ones with meetings, or before anything is booked, the days the person gave hours
    /// for.
    /// </summary>
    public IReadOnlyList<DateOnly> Dates => Days.Count > 0
        ? [.. Days.Select(day => day.Date)]
        : [.. Person.Availability.Select(window => window.Time.Day).Distinct().Order()];

    /// <summary>
    /// Lays out the days for an investor or a presenter. Meetings go by day and time, each with a note on what comes
    /// between it and the one before on the same day: free time, or a move to another hotel.
    /// </summary>
    public static ScheduleSheet Build(
        ParticipantSummary person,
        bool isInvestor,
        IEnumerable<MeetingSummary> meetings,
        IReadOnlyDictionary<int, Guid?> counterpartIcons,
        IReadOnlyDictionary<int, SectorIcon> sectorIcons)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(meetings);
        ArgumentNullException.ThrowIfNull(counterpartIcons);
        ArgumentNullException.ThrowIfNull(sectorIcons);

        var days = meetings
            .Where(meeting => meeting.Status == ReservationStatus.Confirmed)
            .GroupBy(meeting => meeting.Time.Day)
            .OrderBy(day => day.Key)
            .Select(day =>
            {
                var entries = new List<SheetMeeting>();
                MeetingSummary? previous = null;
                foreach (var meeting in day.OrderBy(meeting => meeting.Time))
                {
                    var (withId, withName) = isInvestor ? (meeting.PresenterId, meeting.PresenterName) : (meeting.InvestorId, meeting.InvestorName);
                    entries.Add(new SheetMeeting(
                        meeting,
                        withName,
                        counterpartIcons.GetValueOrDefault(withId),
                        sectorIcons.GetValueOrDefault(meeting.SectorId),
                        SheetGap.Between(previous, meeting)));
                    previous = meeting;
                }

                return new SheetDay(day.Key, entries);
            })
            .ToList();

        var sectors = person.Availability
            .GroupBy(window => (window.SectorName, window.SectorIcon))
            .Select(sector => new SheetSector(sector.Key.SectorName, sector.Key.SectorIcon, [.. sector.Select(window => window.Time).Order()]))
            .ToList();

        return new ScheduleSheet(person, isInvestor, sectors, days);
    }
}

/// <summary>One day of someone's schedule.</summary>
public sealed record SheetDay(DateOnly Date, IReadOnlyList<SheetMeeting> Meetings)
{
    public TimeOnly Starts => Meetings[0].Meeting.Time.Start;

    public TimeOnly Ends => Meetings[^1].Meeting.Time.End;
}

/// <summary>A sector someone meets about, and the hours they gave for it, by day.</summary>
public sealed record SheetSector(string Name, SectorIcon Icon, IReadOnlyList<TimeRange> Hours);

/// <summary>A meeting from one side: who it's with, and what comes before it.</summary>
public sealed record SheetMeeting(MeetingSummary Meeting, string With, Guid? WithIconId, SectorIcon SectorIcon, SheetGap Before);

public enum SheetGapKind
{
    /// <summary>The first meeting of a day, or straight on in the same hotel.</summary>
    None,

    /// <summary>Free time, staying in the same hotel.</summary>
    Break,

    /// <summary>On to another hotel, with time to get there.</summary>
    Move,

    /// <summary>On to another hotel with less than <see cref="TravelCheck.Buffer"/> to get there.</summary>
    Rush,
}

/// <summary>What happens between one meeting and the next.</summary>
public sealed record SheetGap(SheetGapKind Kind, TimeSpan Length, string? Hotel)
{
    public static readonly SheetGap None = new(SheetGapKind.None, TimeSpan.Zero, null);

    public static SheetGap Between(MeetingSummary? previous, MeetingSummary next)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (previous is null || previous.Time.Day != next.Time.Day)
        {
            return None;
        }

        var length = TravelCheck.GapBetween(previous.Time, next.Time);
        if (previous.HotelId == next.HotelId)
        {
            return length > TimeSpan.Zero ? new SheetGap(SheetGapKind.Break, length, null) : None;
        }

        return new SheetGap(length < TravelCheck.Buffer ? SheetGapKind.Rush : SheetGapKind.Move, length, next.HotelName);
    }
}
