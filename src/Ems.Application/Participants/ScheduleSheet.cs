using Ems.Application.Reservations;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;

namespace Ems.Application.Participants;

/// <summary>One person's day on a single page, to print or send: who they are, then each meeting in order.</summary>
public sealed record ScheduleSheet(
    ParticipantSummary Person,
    bool IsInvestor,
    DateOnly Day,
    IReadOnlyList<SheetSector> Sectors,
    IReadOnlyList<SheetMeeting> Meetings)
{
    public int HotelCount => Meetings.Select(entry => entry.Meeting.HotelId).Distinct().Count();

    /// <summary>
    /// Lays out the day for an investor or a presenter. Meetings go in time order, each with a note on what comes
    /// between it and the one before: free time, or a move to another hotel.
    /// </summary>
    public static ScheduleSheet Build(
        ParticipantSummary person,
        bool isInvestor,
        DateOnly day,
        IEnumerable<MeetingSummary> meetings,
        IReadOnlyDictionary<int, Guid?> counterpartIcons,
        IReadOnlyDictionary<int, SectorIcon> sectorIcons)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(meetings);
        ArgumentNullException.ThrowIfNull(counterpartIcons);
        ArgumentNullException.ThrowIfNull(sectorIcons);

        var entries = new List<SheetMeeting>();
        MeetingSummary? previous = null;
        foreach (var meeting in meetings.Where(meeting => meeting.Status == ReservationStatus.Confirmed).OrderBy(meeting => meeting.Time.Start))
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

        var sectors = person.Availability
            .GroupBy(window => (window.SectorName, window.SectorIcon))
            .Select(sector => new SheetSector(sector.Key.SectorName, sector.Key.SectorIcon, [.. sector.Select(window => window.Time).OrderBy(time => time.Start)]))
            .ToList();

        return new ScheduleSheet(person, isInvestor, day, sectors, entries);
    }
}

/// <summary>A sector someone meets about, and the hours they gave for it.</summary>
public sealed record SheetSector(string Name, SectorIcon Icon, IReadOnlyList<TimeRange> Hours);

/// <summary>A meeting from one side: who it's with, and what comes before it.</summary>
public sealed record SheetMeeting(MeetingSummary Meeting, string With, Guid? WithIconId, SectorIcon SectorIcon, SheetGap Before);

public enum SheetGapKind
{
    /// <summary>The first meeting of the day, or straight on in the same hotel.</summary>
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
        if (previous is null)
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
