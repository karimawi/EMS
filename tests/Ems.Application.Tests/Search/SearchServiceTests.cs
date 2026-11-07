using Ems.Application.Reservations;
using Ems.Application.Search;
using Ems.Application.Tests.Support;

namespace Ems.Application.Tests.Search;

public sealed class SearchServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
        await _db.Get<IBookingService>().BookAsync(
            new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 13)));
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Finds_people_and_places_by_any_part_of_their_name_ignoring_case()
    {
        var index = await _db.Get<ISearchService>().LoadAsync();

        Assert.Equal((SearchKind.Investor, _brief.CibId), Top(index, "cib"));
        Assert.Equal((SearchKind.Hotel, _brief.HiltonId), Top(index, "hilt"));
        Assert.Equal((SearchKind.Room, _brief.Room2Id), Top(index, "room 2"));
        Assert.Equal((SearchKind.Sector, _brief.Restaurants), Top(index, "Restaurants"));
    }

    [Fact]
    public async Task Finds_a_meeting_by_both_names_or_by_when_it_starts()
    {
        var index = await _db.Get<ISearchService>().LoadAsync();

        var meeting = Assert.Single(index.Find("CIB Oltob"));
        Assert.Equal("CIB meets Oltob", meeting.Title);
        Assert.Equal("Sun 8 Nov, 1:00 PM – 2:00 PM · Restaurants · Hilton, Conference Room 1", meeting.Detail);
        Assert.All(["1pm", "1 PM", "13:00", "1"], time => Assert.Contains(index.Find(time), hit => hit.Kind == SearchKind.Meeting));
        Assert.DoesNotContain(index.Find("2pm"), hit => hit.Kind == SearchKind.Meeting);
    }

    [Theory]
    [InlineData("1pm", 13, 0)]
    [InlineData("1:30PM", 13, 30)]
    [InlineData("12pm", 12, 0)]
    [InlineData("9am", 9, 0)]
    [InlineData("13:00", 13, 0)]
    [InlineData("3", 15, 0)]
    [InlineData("10", 10, 0)]
    public void Reads_times_the_way_people_type_them(string word, int hour, int minute)
    {
        Assert.Equal(new TimeOnly(hour, minute), SearchIndex.ParseTime(word));
    }

    [Theory]
    [InlineData("Hilton")]
    [InlineData("25:00")]
    [InlineData("1:75")]
    public void Ignores_words_that_are_not_times(string word)
    {
        Assert.Null(SearchIndex.ParseTime(word));
    }

    [Fact]
    public async Task Finds_nothing_until_something_is_typed()
    {
        Assert.Empty((await _db.Get<ISearchService>().LoadAsync()).Find("   "));
    }

    private static (SearchKind, int) Top(SearchIndex index, string text) => index.Find(text) is [var first, ..] ? (first.Kind, first.Id) : default;
}
