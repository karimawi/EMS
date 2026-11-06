using Ems.Domain.Organizations;

namespace Ems.Domain.Tests.Organizations;

public sealed class WebAddressTests
{
    [Theory]
    [InlineData("efgholding.com", "https://efgholding.com/")]
    [InlineData("  EFGHolding.COM  ", "https://efgholding.com/")]
    [InlineData("https://www.efgholding.com", "https://www.efgholding.com/")]
    [InlineData("http://cibeg.com/English", "http://cibeg.com/English")]
    [InlineData("https://cibeg.com/en?utm_source=mail#top", "https://cibeg.com/en")]
    public void Tidies_what_people_type(string typed, string expected)
    {
        Assert.True(WebAddress.TryParse(typed, out var website));
        Assert.Equal(expected, website.AbsoluteUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a website")]
    [InlineData("localhost")]
    [InlineData("intranet")]
    [InlineData("http://127.0.0.1")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://[::1]/")]
    [InlineData("https://printer.local")]
    [InlineData("https://efgholding.com:8443")]
    [InlineData("https://admin:secret@efgholding.com")]
    [InlineData("ftp://efgholding.com")]
    [InlineData("javascript:alert(1)")]
    public void Refuses_anything_that_is_not_a_public_website(string typed)
    {
        Assert.False(WebAddress.TryParse(typed, out _));
    }

    [Fact]
    public void Refuses_addresses_too_long_to_store()
    {
        Assert.False(WebAddress.TryParse("https://efgholding.com/" + new string('a', WebAddress.MaxLength), out _));
    }
}
