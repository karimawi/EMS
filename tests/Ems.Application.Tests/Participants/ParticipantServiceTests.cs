using Ems.Application.Common;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Participants;
using Ems.Domain.Sectors;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Participants;

public sealed class ParticipantServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    private IParticipantService<Investor> Investors => _db.Get<IParticipantService<Investor>>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Lists_each_sector_window_with_its_name_and_icon()
    {
        var cib = (await Investors.ListAsync()).Single();

        Assert.Equal(["Finance", "IT", "Real Estate", "Restaurants"], cib.SectorNames);
        Assert.Equal(
            [SectorIcon.Finance, SectorIcon.Technology, SectorIcon.RealEstate, SectorIcon.Restaurants],
            cib.Availability.Select(window => window.SectorIcon));
        Assert.All(cib.Availability, window => Assert.Equal("1:00 PM – 4:00 PM", window.Time.ToString()));
    }

    [Fact]
    public async Task Supports_the_brief_example_of_different_hours_per_sector()
    {
        var created = await Investors.CreateAsync(Person(
            "Investor X", Window(_brief.Finance, 10, 13), Window(_brief.Sectors["Retail"], 16, 20)));

        var form = (await Investors.GetForEditAsync(created.Value))?.Input;

        Assert.NotNull(form);
        Assert.Equal([(10, 13), (16, 20)], form.Availability.Select(window => (window.Start!.Value.Hour, window.End!.Value.Hour)));
    }

    [Fact]
    public async Task Names_are_unique_per_role_regardless_of_case()
    {
        var duplicate = await Investors.CreateAsync(Person("cib", Window(_brief.Finance, 9, 10)));
        var presenterNamedCib = await _db.Get<IParticipantService<Presenter>>().CreateAsync(Person("CIB", Window(_brief.Finance, 9, 10)));

        Assert.Equal(ErrorKind.Conflict, duplicate.Error?.Kind);
        Assert.True(presenterNamedCib.IsSuccess);
    }

    [Fact]
    public async Task Validates_the_form_before_touching_the_database()
    {
        var input = Person("Too short", Window(_brief.Finance, 9, 9));
        input.Mobile = "call me";

        var outcome = await Investors.CreateAsync(input);

        Assert.Equal(ErrorKind.Validation, outcome.Error?.Kind);
        Assert.Contains("That isn't a phone number. Write it like 010 01234567.", outcome.Error!.Message, StringComparison.Ordinal);
        Assert.Contains("end time must be after the start time", outcome.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Keeps_the_mobile_with_its_country_code_however_it_was_typed()
    {
        var local = Person("Beltone", Window(_brief.Finance, 13, 14));
        local.Mobile = "0100 555 0199";
        var abroad = Person("Gulf Capital", Window(_brief.Finance, 13, 14));
        abroad.Mobile = "+971 50 123 4567";

        var beltone = await Investors.CreateAsync(local);
        var gulf = await Investors.CreateAsync(abroad);

        var investors = await Investors.ListAsync();
        Assert.Equal("+201005550199", investors.Single(investor => investor.Id == beltone.Value).Mobile);
        Assert.Equal("+971501234567", investors.Single(investor => investor.Id == gulf.Value).Mobile);
    }

    [Fact]
    public async Task A_company_landline_is_accepted_too()
    {
        var input = Person("Commercial International Bank", Window(_brief.Finance, 13, 14));
        input.Mobile = "02 3567 9700";

        var outcome = await Investors.CreateAsync(input);

        Assert.True(outcome.IsSuccess, outcome.Error?.Message);
        Assert.Equal("+20235679700", (await Investors.ListAsync()).Single(investor => investor.Id == outcome.Value).Mobile);
    }

    [Fact]
    public async Task Availability_cannot_shrink_under_a_confirmed_meeting()
    {
        await BookCibWithOltobAt(14);
        var form = (await Investors.GetForEditAsync(_brief.CibId))!.Input;
        form.Availability.RemoveAll(window => window.SectorId == _brief.Restaurants);

        var outcome = await Investors.UpdateAsync(_brief.CibId, form);

        Assert.Equal(ErrorKind.Validation, outcome.Error?.Kind);
        Assert.Contains("2:00 PM – 3:00 PM", outcome.Error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Saving_a_stale_form_reports_a_conflict_instead_of_overwriting()
    {
        var staleForm = (await Investors.GetForEditAsync(_brief.CibId))!.Input;
        var freshForm = (await Investors.GetForEditAsync(_brief.CibId))!.Input;
        freshForm.Email = "deals@cib.example";
        Assert.True((await Investors.UpdateAsync(_brief.CibId, freshForm)).IsSuccess);

        staleForm.Mobile = "+20 122 000 0000";
        var outcome = await Investors.UpdateAsync(_brief.CibId, staleForm);

        Assert.Equal(ErrorKind.Conflict, outcome.Error?.Kind);
    }

    [Fact]
    public async Task Deleting_requires_cancelling_confirmed_meetings_first()
    {
        var meetingId = await BookCibWithOltobAt(13);

        var refused = await Investors.DeleteAsync(_brief.CibId);
        await _db.Get<IReservationService>().CancelAsync(meetingId, "Investor withdrew");
        var deleted = await Investors.DeleteAsync(_brief.CibId);

        Assert.Equal(ErrorKind.Conflict, refused.Error?.Kind);
        Assert.True(deleted.IsSuccess);
        Assert.Empty(await Investors.ListAsync());
    }

    private async Task<int> BookCibWithOltobAt(int hour)
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, hour);
        var booked = await _db.Get<IBookingService>().BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot));
        return booked.Value;
    }
}
