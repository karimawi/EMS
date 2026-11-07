using Ems.Application.Common;

namespace Ems.Application.Tests.Common;

public sealed class PhoneRulesTests
{
    [Theory]
    [InlineData("0100 555 0101", "EG", "+201005550101")]
    [InlineData("01005550101", "EG", "+201005550101")]
    [InlineData("+20 100 555 0101", "EG", "+201005550101")]
    [InlineData("0020 100 555 0101", "EG", "+201005550101")]
    [InlineData("07400 123456", "GB", "+447400123456")]
    [InlineData("+44 7400 123456", "EG", "+447400123456")]
    [InlineData("(201) 555-0123", "US", "+12015550123")]
    public void A_real_mobile_number_comes_back_in_international_form(string typed, string region, string stored) =>
        Assert.Equal(new PhoneCheck(stored, null), PhoneRules.Check(typed, region, mobile: true));

    [Theory]
    [InlineData("", "Enter a mobile number.")]
    [InlineData("call me", "That isn't a phone number. Write it like 010 01234567.")]
    [InlineData("0100 555 01", "That isn't a valid number in Egypt. Write it like 010 01234567.")]
    [InlineData("+44 7400 1234", "That isn't a valid number in United Kingdom. Write it like 07400 123456.")]
    public void A_mobile_number_that_cannot_be_dialled_says_why(string typed, string problem) =>
        Assert.Equal(new PhoneCheck(null, problem), PhoneRules.Check(typed, "EG", mobile: true));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_landline_is_fine_too(bool mobile) =>
        Assert.Equal("+20225550101", PhoneRules.Check("02 2555 0101", "EG", mobile).Number);

    [Theory]
    [InlineData("+201005550101", PhoneKind.Mobile)]
    [InlineData("01005550101", PhoneKind.Mobile)]
    [InlineData("+20 2 35679700", PhoneKind.Landline)]
    [InlineData("+44 20 7946 0958", PhoneKind.Landline)]
    [InlineData("+44 7400 123456", PhoneKind.Mobile)]
    [InlineData("+1 201 555 0123", PhoneKind.Unknown)] // US mobiles and landlines share ranges.
    [InlineData("0100 555", PhoneKind.Unknown)]
    [InlineData(null, PhoneKind.Unknown)]
    public void Tells_mobiles_from_landlines_where_the_numbering_plan_can(string? number, PhoneKind kind) =>
        Assert.Equal(kind, PhoneRules.KindOf(number, "EG"));

    [Theory]
    [InlineData("+201005550101", "+20 10 05550101")]
    [InlineData("+20 100 555 0101", "+20 10 05550101")]
    [InlineData("01005550300", "+20 10 05550300")]
    [InlineData("+447400123456", "+44 7400 123456")]
    [InlineData("call me", "call me")]
    public void Stored_numbers_are_shown_with_their_country_code(string stored, string shown) =>
        Assert.Equal(shown, PhoneRules.Display(stored, "EG"));

    [Theory]
    [InlineData("0100 555", true)]
    [InlineData("1005550", true)]
    [InlineData("+20 10 0555", true)]
    [InlineData("0101", true)]
    [InlineData("0200", false)]
    [InlineData("01", false)]
    [InlineData("CIB", false)]
    public void Searching_finds_a_number_however_either_is_written(string search, bool found) =>
        Assert.Equal(found, PhoneRules.Matches("+201005550101", search, "EG"));

    [Theory]
    [InlineData("20", "EG")]
    [InlineData("44", "GB")]
    [InlineData("1", "US")]
    [InlineData("999", "EG")]
    [InlineData(null, "EG")]
    public void The_configured_calling_code_picks_the_home_country(string? dialCode, string region) =>
        Assert.Equal(region, PhoneRules.RegionForDialCode(dialCode));

    [Fact]
    public void A_number_written_with_its_country_code_says_where_it_is_from()
    {
        Assert.Equal("GB", PhoneRules.RegionOf("+44 7400 123456"));
        Assert.Null(PhoneRules.RegionOf("0100 555 0101"));
        Assert.Equal("010 05550101", PhoneRules.National("+201005550101", "EG"));
    }

    [Fact]
    public void Every_country_is_listed_once_by_name_with_its_calling_code()
    {
        Assert.Equal(PhoneRules.Countries.Count, PhoneRules.Countries.Select(country => country.Region).Distinct().Count());
        Assert.Contains(new PhoneCountry("EG", 20, "Egypt"), PhoneRules.Countries);
        Assert.Contains(new PhoneCountry("AE", 971, "United Arab Emirates"), PhoneRules.Countries);
    }
}
