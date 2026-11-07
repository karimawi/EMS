using Ems.Application.Common;
using Ems.Application.Organizations;
using Ems.Application.Participants;
using Ems.Application.Tests.Support;
using Ems.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Participants;

public sealed class CompanyIconTests : IAsyncLifetime
{
    private const string EfgWebsite = "https://efgholding.com/";
    private const string CibWebsite = "https://www.cibeg.com/";

    private TestDatabase _db = null!;
    private IReadOnlyDictionary<string, int> _sectors = null!;

    private IParticipantService<Investor> Investors => _db.Get<IParticipantService<Investor>>();

    private ICompanyIconService Icons => _db.Get<ICompanyIconService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _sectors = await _db.SectorsAsync();
        _db.Icons.Offer(EfgWebsite, Images.Png(1));
        _db.Icons.Offer(CibWebsite, Images.Png(2));
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Companies_that_never_went_through_a_form_get_their_icons_in_the_background()
    {
        var cancellation = TestContext.Current.CancellationToken;
        await using (var db = _db.CreateContext())
        {
            db.Investors.Add(Ems.Domain.Participants.Investor.Create("EFG Hermes", "+20235356499", email: null, website: "efgholding.com"));
            db.Investors.Add(Ems.Domain.Participants.Investor.Create("Quiet Capital", "+20235356400", email: null, website: "quiet.example"));
            db.Hotels.Add(new Ems.Domain.Hotels.Hotel("CIB Tower Hotel", "Cairo", address: null, phone: null, email: null, starRating: null, website: "www.cibeg.com"));
            await db.SaveChangesAsync(cancellation);
        }

        var backfill = _db.Get<ICompanyIconBackfill>();
        var filled = await backfill.FillMissingAsync(cancellation);

        Assert.Equal(2, filled);
        var investors = await Investors.ListAsync(cancellation);
        Assert.NotNull(investors.Single(investor => investor.Name == "EFG Hermes").IconId);
        Assert.Null(investors.Single(investor => investor.Name == "Quiet Capital").IconId);
        Assert.NotNull((await _db.Get<Ems.Application.Hotels.IHotelService>().ListAsync(cancellation)).Single().IconId);

        // The website with nothing to offer isn't asked again straight away.
        var lookups = _db.Icons.Lookups.Count;
        Assert.Equal(0, await backfill.FillMissingAsync(cancellation));
        Assert.Equal(lookups, _db.Icons.Lookups.Count);
    }

    [Fact]
    public async Task Registering_with_a_website_pulls_the_icon_from_it()
    {
        var created = await Investors.CreateAsync(Investor("EFG Hermes", website: "EFGHolding.com"));

        var investor = (await Investors.ListAsync()).Single();
        var icon = await Icons.GetAsync(investor.IconId!.Value);
        var form = (await Investors.GetForEditAsync(created.Value))!;

        Assert.Equal(EfgWebsite, investor.Website);
        Assert.Equal("image/png", icon!.ContentType);
        Assert.Equal(Images.Png(1), icon.Content);
        Assert.Equal("https://efgholding.com/apple-touch-icon.png", form.Icons.DetectedIconSource);
    }

    [Fact]
    public async Task A_website_without_an_icon_still_saves_and_shows_initials()
    {
        var created = await Investors.CreateAsync(Investor("Nile Capital Partners", website: "nilecapital.example.com"));

        Assert.True(created.IsSuccess);
        Assert.Null((await Investors.ListAsync()).Single().IconId);
    }

    [Fact]
    public async Task An_uploaded_icon_wins_and_reset_goes_back_to_the_detected_one()
    {
        var id = (await Investors.CreateAsync(Investor("EFG Hermes", website: EfgWebsite))).Value;
        var detectedId = await IconIdAsync(id);

        var form = (await Investors.GetForEditAsync(id))!.Input;
        form.UploadedIcon = Icons.CheckUpload(Images.RealGif()).Value;
        Assert.True((await Investors.UpdateAsync(id, form)).IsSuccess);
        var customId = await IconIdAsync(id);
        Assert.Equal("image/png", (await Icons.GetAsync(customId))!.ContentType); // uploads are squared into a PNG

        form = (await Investors.GetForEditAsync(id))!.Input;
        form.UseDetectedIcon = true;
        Assert.True((await Investors.UpdateAsync(id, form)).IsSuccess);

        Assert.Equal(detectedId, await IconIdAsync(id));
        Assert.Null(await Icons.GetAsync(customId));
    }

    [Fact]
    public async Task A_new_website_brings_a_new_icon_and_the_old_one_is_deleted()
    {
        var id = (await Investors.CreateAsync(Investor("CIB", website: EfgWebsite))).Value;
        var oldIconId = await IconIdAsync(id);

        var form = (await Investors.GetForEditAsync(id))!.Input;
        form.Website = CibWebsite;
        Assert.True((await Investors.UpdateAsync(id, form)).IsSuccess);

        var newIcon = await Icons.GetAsync(await IconIdAsync(id));
        Assert.Equal(Images.Png(2), newIcon!.Content);
        Assert.Null(await Icons.GetAsync(oldIconId));
    }

    [Fact]
    public async Task Saving_without_changing_the_website_does_not_look_it_up_again()
    {
        var id = (await Investors.CreateAsync(Investor("EFG Hermes", website: EfgWebsite))).Value;
        var form = (await Investors.GetForEditAsync(id))!.Input;
        form.Email = "ir@efg.example.com";

        Assert.True((await Investors.UpdateAsync(id, form)).IsSuccess);
        Assert.Single(_db.Icons.Lookups);
    }

    [Fact]
    public async Task Clearing_the_website_drops_its_icon()
    {
        var id = (await Investors.CreateAsync(Investor("EFG Hermes", website: EfgWebsite))).Value;
        var iconId = await IconIdAsync(id);

        var form = (await Investors.GetForEditAsync(id))!.Input;
        form.Website = "   ";
        Assert.True((await Investors.UpdateAsync(id, form)).IsSuccess);

        Assert.Null((await Investors.ListAsync()).Single().IconId);
        Assert.Null(await Icons.GetAsync(iconId));
    }

    [Fact]
    public async Task Deleting_a_participant_deletes_their_icons()
    {
        var input = Investor("EFG Hermes", website: EfgWebsite);
        input.UploadedIcon = Icons.CheckUpload(Images.RealGif()).Value;
        var id = (await Investors.CreateAsync(input)).Value;

        Assert.True((await Investors.DeleteAsync(id)).IsSuccess);

        await using var db = _db.CreateContext();
        Assert.Empty(await db.CompanyIcons.ToListAsync());
    }

    [Fact]
    public void Turns_down_uploads_that_are_not_images()
    {
        var upload = Icons.CheckUpload("not an image"u8.ToArray());

        Assert.Equal(ErrorKind.Validation, upload.Error?.Kind);
        Assert.Contains("isn't a PNG", upload.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Turns_down_a_website_that_is_not_public()
    {
        var outcome = await Investors.CreateAsync(Investor("Sneaky", website: "http://169.254.169.254/latest/meta-data"));

        Assert.Equal(ErrorKind.Validation, outcome.Error?.Kind);
        Assert.Contains(ContactRules.WebsiteHint, outcome.Error!.Message, StringComparison.Ordinal);
        Assert.Empty(_db.Icons.Lookups);
    }

    [Fact]
    public async Task The_preview_runs_what_it_finds_through_the_same_checks()
    {
        var found = await Icons.DetectAsync(new Uri(CibWebsite));
        var nothing = await Icons.DetectAsync(new Uri("https://nobody.example.com/"));

        Assert.Equal("image/png", found!.Image.ContentType);
        Assert.StartsWith("data:image/png;base64,", found.Image.ToDataUrl(), StringComparison.Ordinal);
        Assert.Null(nothing);
    }

    private ParticipantInput Investor(string name, string? website)
    {
        var input = Person(name, Window(_sectors["Finance"], 9, 12));
        input.Website = website;
        return input;
    }

    private async Task<Guid> IconIdAsync(int investorId) =>
        (await Investors.ListAsync()).Single(investor => investor.Id == investorId).IconId!.Value;
}
