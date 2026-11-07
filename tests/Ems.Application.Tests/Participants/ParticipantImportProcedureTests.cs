using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Ingestion;
using Ems.Domain.Participants;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Participants;

/// <summary>
/// etl.usp_ImportParticipants, the half of the SSIS participant import that holds the rules. These tests stage rows the
/// way the package's data flow does, then run the procedure the way its Execute SQL task does.
/// </summary>
public sealed class ParticipantImportProcedureTests : IAsyncLifetime
{
    private const string File = "people.csv";

    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Registers_new_people_with_tidy_contact_details_and_merged_hours()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The etl objects only exist on SQL Server.");

        await ImportAsync(
            Row("Investor", " Beltone ", "+20 (100) 555-0199", "deals@beltone.example", "Beltone.com/en?ref=csv", "finance", "2026-11-08", "13:00", "15:00"),
            Row("investor", "BELTONE", "+20 100 555 0199", null, null, "Finance", "2026-11-08", "2:00 PM", "4:00 PM"),
            Row("Investor", "Beltone", "+20 100 555 0199", null, null, "Finance", "2026-11-09", "10:00", "12:00"),
            Row("Presenter", "Fawry", "0100 555 0300", null, null, "Finance", "2026-11-08", "13:00", "14:00"));

        var beltone = (await _db.Get<IParticipantService<Investor>>().ListAsync()).Single(investor => investor.Name == "Beltone");
        Assert.Equal(("+201005550199", "deals@beltone.example", "https://beltone.com/en"), (beltone.Mobile, beltone.Email, beltone.Website));
        Assert.Equal([Hours(13, 16), Hours(10, 12, NextDay)], beltone.Availability.Select(window => window.Time));
        var fawry = (await _db.Get<IParticipantService<Presenter>>().ListAsync()).Single(presenter => presenter.Name == "Fawry");
        Assert.Equal("01005550300", fawry.Mobile);

        // The new people are ordinary participants now: Beltone and Fawry can be matched at once, in the hour they share.
        var option = Assert.Single((await _db.Get<IBookingService>().FindOptionsAsync(beltone.Id, _brief.Finance)).Value);
        Assert.Equal(Hours(13, 14), option.Time);
        Assert.Equal("Fawry", Assert.Single(option.Presenters).Name);
    }

    [Fact]
    public async Task Adds_hours_to_someone_already_registered_and_skips_what_they_already_have()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The etl objects only exist on SQL Server.");
        var stampBefore = await StampAsync(_brief.CibId);

        await ImportAsync(
            Row("Investor", "cib", "+20 100 555 0101", null, null, "Finance", "2026-11-08", "14:00", "15:00"),
            Row("Investor", "CIB", "+20 100 555 0101", null, null, "Energy", "2026-11-09", "09:00", "11:00"));

        var cib = (await _db.Get<IParticipantService<Investor>>().ListAsync()).Single(investor => investor.Id == _brief.CibId);
        Assert.Contains(cib.Availability, window => window.SectorName == "Energy" && window.Time == Hours(9, 11, NextDay));
        Assert.Single(cib.Availability, window => window.SectorName == "Finance");
        Assert.NotEqual(stampBefore, await StampAsync(_brief.CibId));
        Assert.Equal(
            [
                (EtlImportStatus.Skipped, "Already has Finance on Sun 8 Nov, 2:00 PM – 3:00 PM"),
                (EtlImportStatus.Inserted, "Added Energy on Mon 9 Nov, 9:00 AM – 11:00 AM"),
            ],
            (await LogAsync()).Select(log => (log.Status, log.Detail!)));
    }

    [Fact]
    public async Task Rejects_each_row_that_breaks_a_rule_with_the_reason_and_keeps_the_rest()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The etl objects only exist on SQL Server.");

        await ImportAsync(
            Row("Sponsor", "Acme", "+20 100 555 0400", null, null, "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", null, "+20 100 555 0400", null, null, "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", new string('x', 151), "+20 100 555 0400", null, null, "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", "Short Number", "12345", null, null, "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", "Bad Email", "+20 100 555 0401", "nope@", null, "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", "Private Site", "+20 100 555 0402", null, "intranet.local", "Finance", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", "No Sector", "+20 100 555 0403", null, null, "Space Mining", "2026-11-08", "13:00", "14:00"),
            Row("Presenter", "Odd Date", "+20 100 555 0404", null, null, "Finance", "08/11/2026", "13:00", "14:00"),
            Row("Presenter", "No End", "+20 100 555 0405", null, null, "Finance", "2026-11-08", "13:00", null),
            Row("Presenter", "Backwards", "+20 100 555 0406", null, null, "Finance", "2026-11-08", "15:00", "14:00"),
            Row("Presenter", "Too Short", "+20 100 555 0407", null, null, "Finance", "2026-11-08", "13:00", "13:45"),
            Row("Presenter", "Seconds", "+20 100 555 0408", null, null, "Finance", "2026-11-08", "13:00:30", "14:00"),
            Row("Presenter", "Fine", "+20 100 555 0409", null, null, "Finance", "2026-11-08", "13:00", "14:00"));

        Assert.Equal(
            [
                "The role must be Investor or Presenter.",
                "The name is missing.",
                "The name is longer than 150 characters.",
                "The mobile number should have 7 to 15 digits, optionally starting with +.",
                "The email address isn't valid.",
                "The website isn't a public web address, like efgholding.com.",
                "There's no sector called Space Mining.",
                "The day must be a date like 2026-11-08.",
                "Both From and To are needed.",
                "To must be later than From.",
                "The hours are shorter than a one-hour meeting.",
                "Times must be whole minutes.",
                "New, with Finance on Sun 8 Nov, 1:00 PM – 2:00 PM",
            ],
            (await LogAsync()).Select(log => log.Detail));
        var presenters = (await _db.Get<IParticipantService<Presenter>>().ListAsync()).Select(presenter => presenter.Name);
        Assert.Equal(["Fine", "Oltob"], presenters);
        await using var context = _db.CreateContext();
        Assert.Equal(0, await context.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM etl.ParticipantStaging").SingleAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Loading_the_same_file_again_changes_nothing()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The etl objects only exist on SQL Server.");
        string?[][] rows =
        [
            Row("Investor", "Beltone", "+20 100 555 0199", null, null, "Finance", "2026-11-08", "13:00", "16:00"),
            Row("Presenter", "Fawry", "+20 100 555 0300", null, null, "Finance", "2026-11-08", "13:00", "16:00"),
        ];

        await ImportAsync(rows);
        await ImportAsync(rows);

        var logs = await LogAsync();
        Assert.Equal([EtlImportStatus.Inserted, EtlImportStatus.Inserted, EtlImportStatus.Skipped, EtlImportStatus.Skipped], logs.Select(log => log.Status));
        Assert.Equal(2, logs.Select(log => log.ProcessedAt).Distinct().Count());
        Assert.Single((await _db.Get<IParticipantService<Investor>>().ListAsync()), investor => investor.Name == "Beltone");
    }

    private static string?[] Row(
        string? role, string? name, string? mobile, string? email, string? website, string? sector, string? day, string? from, string? to) =>
        [role, name, mobile, email, website, sector, day, from, to];

    // Stages the rows as the data flow does, in order, then runs the procedure as the Execute SQL task does.
    private async Task ImportAsync(params string?[][] rows)
    {
        var cancellation = TestContext.Current.CancellationToken;
        await using var context = _db.CreateContext();
        foreach (var row in rows)
        {
            var parameters = new object[] { new SqlParameter("@file", File) }
                .Concat(row.Select((value, index) => new SqlParameter($"@p{index}", (object?)value ?? DBNull.Value)))
                .ToArray();
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO etl.ParticipantStaging (FileName, [Role], Name, Mobile, Email, Website, Sector, [Day], [From], [To]) " +
                "VALUES (@file, @p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8)",
                parameters,
                cancellation);
        }

        await context.Database.ExecuteSqlRawAsync("EXEC etl.usp_ImportParticipants @FileName = @file", [new SqlParameter("@file", File)], cancellation);

        // The procedure stamps a run with the time it starts; the next run in a test must not share it.
        await Task.Delay(TimeSpan.FromMilliseconds(5), cancellation);
    }

    private async Task<List<EtlImportLog>> LogAsync()
    {
        await using var context = _db.CreateContext();
        return await context.EtlImportLogs.OrderBy(log => log.Id).ToListAsync(TestContext.Current.CancellationToken);
    }

    private async Task<Guid> StampAsync(int investorId)
    {
        await using var context = _db.CreateContext();
        return await context.Investors.Where(investor => investor.Id == investorId).Select(investor => investor.ConcurrencyStamp).SingleAsync(TestContext.Current.CancellationToken);
    }
}
