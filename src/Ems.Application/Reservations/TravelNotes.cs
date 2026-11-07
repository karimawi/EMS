using Ems.Domain.Scheduling;

namespace Ems.Application.Reservations;

/// <summary>How a hotel fits with where the investor and the presenter are just before and just after the hour.</summary>
public sealed record TravelNote(TravelFit Fit, string Message)
{
    public static readonly TravelNote None = new(TravelFit.Unaffected, string.Empty);
}

/// <summary>Puts <see cref="TravelCheck"/>'s findings for both people into a sentence or two.</summary>
internal static class TravelNotes
{
    public static TravelNote Describe(
        IEnumerable<(string Name, TravelFinding Finding)> people, TimeRange time, IReadOnlyDictionary<int, string> hotelNames)
    {
        var findings = people.ToList();
        var fit = findings.Any(person => person.Finding.Fit == TravelFit.HotelChange) ? TravelFit.HotelChange
            : findings.Any(person => person.Finding.Fit == TravelFit.SameHotel) ? TravelFit.SameHotel
            : TravelFit.Unaffected;
        if (fit == TravelFit.Unaffected)
        {
            return TravelNote.None;
        }

        var sentences = findings
            .Where(person => person.Finding.Fit == fit)
            .Select(person => Sentence(person.Name, person.Finding, time, hotelNames));
        return new TravelNote(fit, string.Join(' ', sentences));
    }

    // "CIB is already here from 1:00 PM to 2:00 PM." or "CIB is at Hilton until 2:00 PM, with no time in between."
    private static string Sentence(string name, TravelFinding finding, TimeRange time, IReadOnlyDictionary<int, string> hotelNames)
    {
        var meeting = finding.Neighbour!.Time;
        var before = meeting.End <= time.Start;
        if (finding.Fit == TravelFit.SameHotel)
        {
            var span = $"from {meeting.Start.ToDisplayString()} to {meeting.End.ToDisplayString()}";
            return before ? $"{name} is already here {span}." : $"{name} is here next, {span}.";
        }

        var hotel = hotelNames.GetValueOrDefault(finding.Neighbour.HotelId, "another hotel");
        var gap = TravelCheck.GapBetween(meeting, time);
        var rush = gap == TimeSpan.Zero ? "with no time in between" : $"with only {gap.TotalMinutes:0} minutes in between";
        return before
            ? $"{name} is at {hotel} until {meeting.End.ToDisplayString()}, {rush}."
            : $"{name} has to be at {hotel} by {meeting.Start.ToDisplayString()}, {rush}.";
    }
}
