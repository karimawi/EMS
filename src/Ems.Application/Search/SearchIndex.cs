using System.Globalization;
using System.Text.RegularExpressions;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;

namespace Ems.Application.Search;

/// <summary>What a search result is, in the order results are listed when they match equally well.</summary>
public enum SearchKind
{
    Investor,
    Presenter,
    Meeting,
    Hotel,
    Room,
    Sector,
}

/// <summary>A search result.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">Its id, or for a room, the room's id.</param>
/// <param name="Title">What to show in bold.</param>
/// <param name="Detail">A line underneath with what tells it apart.</param>
/// <param name="IconId">A company's or hotel's icon, if it has one.</param>
/// <param name="SectorIcon">A sector's icon.</param>
/// <param name="HotelId">For a room, its hotel.</param>
/// <param name="Filter">For a meeting, the words that find it on the schedule.</param>
public sealed record SearchHit(
    SearchKind Kind,
    int Id,
    string Title,
    string Detail,
    Guid? IconId = null,
    SectorIcon? SectorIcon = null,
    int? HotelId = null,
    string? Filter = null);

/// <summary>
/// Everything the command palette can find, loaded once when it opens so each keystroke is answered from memory.
/// Every word typed has to appear in a result, so "CIB Oltob" finds their meeting, and a time like "1pm", "1:30 PM" or
/// "13:00" finds the meetings that start then.
/// </summary>
public sealed partial class SearchIndex
{
    private readonly IReadOnlyList<Entry> _entries;

    internal SearchIndex(IReadOnlyList<Entry> entries) => _entries = entries;

    public static SearchIndex Empty { get; } = new([]);

    /// <summary>The best matches, titles that start with the text first.</summary>
    public IReadOnlyList<SearchHit> Find(string? text, int limit = 12)
    {
        // "1 pm" is one word as far as times go.
        var words = SpacedTime().Replace(text ?? string.Empty, "$1$2")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return [];
        }

        var whole = string.Join(' ', words);
        return
        [
            .. _entries
                .Where(entry => words.All(entry.Matches))
                .OrderBy(entry => entry.Hit.Title.StartsWith(whole, StringComparison.OrdinalIgnoreCase) ? 0
                    : entry.Hit.Title.Contains(whole, StringComparison.OrdinalIgnoreCase) ? 1
                    : 2)
                .ThenBy(entry => entry.Hit.Kind)
                .ThenBy(entry => entry.Time?.Start)
                .ThenBy(entry => entry.Hit.Title, StringComparer.OrdinalIgnoreCase)
                .Take(limit)
                .Select(entry => entry.Hit),
        ];
    }

    /// <summary>Reads "1pm", "1:30 PM" or "13:00" as a time of day. A bare 1 to 7 means the afternoon, as at an event.</summary>
    internal static TimeOnly? ParseTime(string word)
    {
        var match = TimePattern().Match(word);
        if (!match.Success)
        {
            return null;
        }

        var hour = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture);
        var minute = match.Groups["minute"].Success ? int.Parse(match.Groups["minute"].Value, CultureInfo.InvariantCulture) : 0;
        hour = match.Groups["half"].Value.ToUpperInvariant() switch
        {
            "PM" when hour < 12 => hour + 12,
            "AM" when hour == 12 => 0,
            "" when hour is >= 1 and <= 7 => hour + 12,
            _ => hour,
        };
        return hour is >= 0 and <= 23 && minute is >= 0 and <= 59 ? new TimeOnly(hour, minute) : null;
    }

    [GeneratedRegex(@"^(?<hour>\d{1,2})(?::(?<minute>\d{2}))?(?<half>am|pm)?$", RegexOptions.IgnoreCase)]
    private static partial Regex TimePattern();

    [GeneratedRegex(@"(\d)\s+(am|pm)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SpacedTime();

    /// <summary>A result with the text it can be found by, and for a meeting, when it is.</summary>
    internal sealed record Entry(SearchHit Hit, string Text, TimeRange? Time = null)
    {
        public bool Matches(string word) =>
            Text.Contains(word, StringComparison.OrdinalIgnoreCase)
            || (Time is { } time && ParseTime(word) is { } at && time.Start == at);
    }
}
