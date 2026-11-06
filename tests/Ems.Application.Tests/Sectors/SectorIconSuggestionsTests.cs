using Ems.Application.Sectors;
using Ems.Domain.Sectors;

namespace Ems.Application.Tests.Sectors;

public sealed class SectorIconSuggestionsTests
{
    [Theory]
    [InlineData("Aviation", SectorIcon.Aviation)]
    [InlineData("Investment Banking", SectorIcon.Investment)]
    [InlineData("Retail Banking", SectorIcon.Finance)]
    [InlineData("Oil & Gas", SectorIcon.OilAndGas)]
    [InlineData("real estate", SectorIcon.RealEstate)]
    [InlineData("E-commerce", SectorIcon.ECommerce)]
    [InlineData("Hospitality", SectorIcon.Hospitality)]
    [InlineData("Hospitals", SectorIcon.Healthcare)]
    [InlineData("Securities", SectorIcon.Investment)]
    [InlineData("Cyber Security", SectorIcon.Cybersecurity)]
    [InlineData("Food & Beverage", SectorIcon.Restaurants)]
    [InlineData("Pharmaceuticals", SectorIcon.Pharma)]
    [InlineData("IT", SectorIcon.Technology)]
    [InlineData("AI", SectorIcon.ArtificialIntelligence)]
    public void Picks_the_icon_the_name_suggests(string name, SectorIcon expected)
    {
        Assert.Equal(expected, SectorIconSuggestions.Suggest(name));
    }

    [Theory]
    [InlineData("Retail", SectorIcon.Retail)] // Has "ai" inside it, but isn't about AI.
    [InlineData("Italian Cuisine", SectorIcon.General)] // Starts with "it", but isn't IT.
    [InlineData("Airbnb Hosts", SectorIcon.General)] // Starts with "air", but isn't aviation.
    public void Short_words_only_match_whole_words(string name, SectorIcon expected)
    {
        Assert.Equal(expected, SectorIconSuggestions.Suggest(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Miscellaneous")]
    public void Falls_back_to_the_general_icon(string? name)
    {
        Assert.Equal(SectorIcon.General, SectorIconSuggestions.Suggest(name));
    }
}
