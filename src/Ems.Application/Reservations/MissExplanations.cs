using Ems.Domain.Matchmaking;
using Ems.Domain.Scheduling;

namespace Ems.Application.Reservations;

/// <summary>Turns a <see cref="MissedMatch"/> into a sentence the person booking can act on.</summary>
internal static class MissExplanations
{
    public static string Describe(MissedMatch miss, ParticipantAgenda investor, ParticipantAgenda presenter, int sectorId, MatchNames names)
    {
        ArgumentNullException.ThrowIfNull(miss);
        ArgumentNullException.ThrowIfNull(names);

        return miss.Reason switch
        {
            MissReason.AlreadyMeeting =>
                $"Already meeting {names.Investor} at {OnDays([miss.Conflicts[0].Time], Start)}. A company pitches to each investor only once.",
            MissReason.NoSharedHours =>
                $"Their {names.Sector} hours ({Hours(presenter, sectorId)}) never overlap {names.Investor}'s ({Hours(investor, sectorId)}) long enough for a meeting.",
            MissReason.NoFreeRoom =>
                $"Both are available {OnDays(miss.SharedTime, Span)}, but no room has a slot open then.",
            MissReason.Busy =>
                $"Both are available {OnDays(miss.SharedTime, Span)}, but {WhoIsBooked(miss.Conflicts, names)}.",
            _ => throw new ArgumentOutOfRangeException(nameof(miss), miss.Reason, "Unknown miss reason."),
        };
    }

    // "MediLink is already booked at 1:00 PM and 2:00 PM on Sat 7 Nov, and CIB at 3:00 PM on Sat 7 Nov"
    private static string WhoIsBooked(IReadOnlyList<HourConflict> conflicts, MatchNames names)
    {
        var presenterBusy = BusyHours(conflicts, MeetingConflict.PresenterBusy);
        var investorBusy = BusyHours(conflicts, MeetingConflict.InvestorBusy);
        return (presenterBusy, investorBusy) switch
        {
            ({ Length: > 0 }, { Length: > 0 }) => $"{names.Presenter} is already booked at {presenterBusy}, and {names.Investor} at {investorBusy}",
            ({ Length: > 0 }, _) => $"{names.Presenter} is already booked at {presenterBusy}",
            _ => $"{names.Investor} is already booked at {investorBusy}",
        };
    }

    private static string BusyHours(IEnumerable<HourConflict> conflicts, MeetingConflict who) =>
        OnDays(conflicts.Where(conflict => conflict.Conflict == who).Select(conflict => conflict.Time), Start);

    private static string Hours(ParticipantAgenda agenda, int sectorId) =>
        OnDays(agenda.Windows.Where(window => window.SectorId == sectorId).Select(window => window.Time), Span);

    private static string Start(TimeRange time) => time.Start.ToDisplayString();

    private static string Span(TimeRange time) => time.ToString();

    // Times grouped by their day: "1:00 PM and 2:00 PM on Sat 7 Nov", or "1:00 PM on Sat 7 Nov; 3:00 PM on Sun 8 Nov".
    private static string OnDays(IEnumerable<TimeRange> times, Func<TimeRange, string> format) =>
        string.Join("; ", times
            .GroupBy(time => time.Day)
            .OrderBy(day => day.Key)
            .Select(day => $"{List(day.Order().Select(format))} on {day.Key.ToDisplayString()}"));

    // "a", "a and b", "a, b and c"
    private static string List(IEnumerable<string> items)
    {
        var all = items.ToArray();
        return all.Length < 2 ? string.Concat(all) : $"{string.Join(", ", all[..^1])} and {all[^1]}";
    }
}

/// <summary>The names a <see cref="MissExplanations"/> sentence mentions.</summary>
internal sealed record MatchNames(string Investor, string Presenter, string Sector);
