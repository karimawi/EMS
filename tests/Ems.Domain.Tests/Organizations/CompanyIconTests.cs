using System.Text;
using Ems.Domain.Common;
using Ems.Domain.Hotels;
using Ems.Domain.Organizations;
using Ems.Domain.Participants;

namespace Ems.Domain.Tests.Organizations;

public sealed class CompanyIconTests
{
    private static readonly DateTime Now = new(2026, 11, 6, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Uri Source = new("https://efgholding.com/icons/favicon.ico");
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

    public static TheoryData<byte[], string?> Files => new()
    {
        { Png, "image/png" },
        { [0xFF, 0xD8, 0xFF, 0xE0], "image/jpeg" },
        { "GIF89a"u8.ToArray(), "image/gif" },
        { [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBPVP8 "u8], "image/webp" },
        { [0x00, 0x00, 0x01, 0x00, 0x01, 0x00], "image/x-icon" },
        { Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?>\n<!-- logo -->\n<svg xmlns=\"http://www.w3.org/2000/svg\"/>"), "image/svg+xml" },
        { Encoding.UTF8.GetBytes("<!DOCTYPE html><html><body>Not found</body></html>"), null },
        { "%PDF-1.7"u8.ToArray(), null },
        { [], null },
    };

    [Theory]
    [MemberData(nameof(Files))]
    public void Tells_the_image_type_from_the_bytes_alone(byte[] content, string? expected)
    {
        Assert.Equal(expected, ImageFormat.Detect(content));
    }

    [Fact]
    public void Takes_its_content_type_from_the_bytes_and_remembers_where_it_came_from()
    {
        var icon = CompanyIcon.Create(Png, Source, Now);

        Assert.Equal("image/png", icon.ContentType);
        Assert.Equal(Source.AbsoluteUri, icon.SourceUrl);
        Assert.NotEqual(Guid.Empty, icon.Id);
    }

    [Fact]
    public void Refuses_files_that_are_not_images_or_are_too_big()
    {
        Assert.Throws<DomainException>(() => CompanyIcon.Create("hello"u8.ToArray(), source: null, Now));
        Assert.Throws<DomainException>(() => CompanyIcon.Create([.. Png, .. new byte[CompanyIcon.MaxBytes]], source: null, Now));
    }

    [Fact]
    public void A_custom_icon_wins_until_it_is_reset()
    {
        var investor = Investor.Create("EFG Hermes", "+20 100 555 0101", email: null, website: "efgholding.com");
        var detected = CompanyIcon.Create(Png, Source, Now);
        var custom = CompanyIcon.Create(Png, source: null, Now);

        investor.UseDetectedIcon(detected);
        investor.UseCustomIcon(custom);
        Assert.Equal(custom.Id, investor.IconId);

        investor.ResetIcon();
        Assert.Equal(detected.Id, investor.IconId);
    }

    [Fact]
    public void A_new_website_drops_the_icon_that_came_from_the_old_one()
    {
        var investor = Investor.Create("EFG Hermes", "+20 100 555 0101", email: null, website: "efghermes.com");
        investor.UseDetectedIcon(CompanyIcon.Create(Png, Source, Now));

        investor.UpdateContact("EFG Hermes", "+20 100 555 0101", email: null, website: "EFGHolding.com");

        Assert.Equal("https://efgholding.com/", investor.Website);
        Assert.Null(investor.DetectedIconId);
    }

    [Fact]
    public void Retyping_the_same_website_keeps_its_icon()
    {
        var investor = Investor.Create("EFG Hermes", "+20 100 555 0101", email: null, website: "efgholding.com");
        var detected = CompanyIcon.Create(Png, Source, Now);
        investor.UseDetectedIcon(detected);

        investor.UpdateContact("EFG Hermes", "+20 100 555 0101", email: null, website: "https://EFGHolding.com/");

        Assert.Equal(detected.Id, investor.DetectedIconId);
    }

    [Fact]
    public void Hotels_follow_the_same_rules()
    {
        var hotel = new Hotel("Hilton Cairo", "Cairo", website: "hilton.com");
        hotel.UseDetectedIcon(CompanyIcon.Create(Png, Source, Now));
        var custom = CompanyIcon.Create(Png, source: null, Now);
        hotel.UseCustomIcon(custom);

        hotel.Update("Hilton Cairo", "Cairo", null, null, null, null, website: "hiltonhotels.com");

        Assert.Equal("https://hiltonhotels.com/", hotel.Website);
        Assert.Null(hotel.DetectedIconId);
        Assert.Equal(custom.Id, hotel.IconId);
    }

    [Fact]
    public void Only_takes_a_detected_icon_from_a_website_it_has()
    {
        var noWebsite = Presenter.Create("Oltob", "+20 122 555 0201", email: null, website: null);
        var withWebsite = Presenter.Create("Oltob", "+20 122 555 0201", email: null, website: "oltob.example.com");

        Assert.Throws<DomainException>(() => noWebsite.UseDetectedIcon(CompanyIcon.Create(Png, Source, Now)));
        Assert.Throws<DomainException>(() => withWebsite.UseDetectedIcon(CompanyIcon.Create(Png, source: null, Now)));
    }
}
