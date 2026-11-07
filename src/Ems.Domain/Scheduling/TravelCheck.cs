namespace Ems.Domain.Scheduling;

/// <summary>A meeting someone already has, and the hotel it's in.</summary>
public sealed record Whereabouts(TimeRange Time, int HotelId);

/// <summary>How a hotel fits with where someone is just before and just after an hour.</summary>
public enum TravelFit
{
    /// <summary>Nothing close enough on either side to matter.</summary>
    Unaffected,

    /// <summary>They're already in this hotel right before or right after.</summary>
    SameHotel,

    /// <summary>They'd have to get to or from another hotel in less than <see cref="TravelCheck.Buffer"/>.</summary>
    HotelChange,
}

/// <summary>What <see cref="TravelCheck"/> found, and the meeting that decided it.</summary>
public sealed record TravelFinding(TravelFit Fit, Whereabouts? Neighbour)
{
    public static readonly TravelFinding Unaffected = new(TravelFit.Unaffected, null);
}

/// <summary>
/// The rules let someone meet at Hilton from 1 to 2 and at another hotel from 2 to 3, but nobody gets across town in
/// no time at all. This looks at the meetings either side of an hour and says whether a hotel keeps someone where they
/// already are, or makes them change hotels back to back.
/// </summary>
public static class TravelCheck
{
    /// <summary>The least time it takes to get from one hotel to another. Anything less is a back-to-back change.</summary>
    public static readonly TimeSpan Buffer = TimeSpan.FromMinutes(30);

    /// <summary>
    /// How <paramref name="hotelId"/> fits someone with these <paramref name="meetings"/> for <paramref name="time"/>.
    /// A hotel change outweighs staying put, since the change is the one that can go wrong.
    /// </summary>
    public static TravelFinding Check(IEnumerable<Whereabouts> meetings, TimeRange time, int hotelId)
    {
        ArgumentNullException.ThrowIfNull(meetings);

        var neighbours = meetings
            .Where(meeting => EndsJustBefore(meeting.Time, time) || StartsJustAfter(meeting.Time, time))
            .OrderBy(meeting => meeting.Time)
            .ToList();

        if (neighbours.FirstOrDefault(meeting => meeting.HotelId != hotelId) is { } elsewhere)
        {
            return new TravelFinding(TravelFit.HotelChange, elsewhere);
        }

        return neighbours.FirstOrDefault() is { } here ? new TravelFinding(TravelFit.SameHotel, here) : TravelFinding.Unaffected;
    }

    /// <summary>How long someone has between this meeting and <paramref name="time"/>, whichever comes first.</summary>
    public static TimeSpan GapBetween(TimeRange meeting, TimeRange time) =>
        meeting.End <= time.Start ? time.Start - meeting.End : meeting.Start - time.End;

    // Only meetings on the same day count: nobody travels overnight between two of them.
    private static bool EndsJustBefore(TimeRange meeting, TimeRange time) =>
        meeting.Day == time.Day && meeting.End <= time.Start && time.Start - meeting.End < Buffer;

    private static bool StartsJustAfter(TimeRange meeting, TimeRange time) =>
        meeting.Day == time.Day && meeting.Start >= time.End && meeting.Start - time.End < Buffer;
}
