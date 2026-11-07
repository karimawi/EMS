using System.Text;
using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Application.Hotels;
using Ems.Application.Tests.Support;
using Ems.Domain.Ingestion;

namespace Ems.Application.Tests.Hotels;

public sealed class IngestionServiceTests : IAsyncLifetime
{
    private const string Header = "Name,City,Address,Phone,Email,StarRating\n";

    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync() => _db = await TestDatabase.CreateAsync();

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    private IIngestionService Ingestion => _db.Get<IIngestionService>();

    [Fact]
    public async Task Drops_a_hotel_file_into_the_watch_folder_without_overwriting_one_still_waiting()
    {
        var first = await Ingestion.DropAsync(IngestionKind.Hotels, Csv("new-hotels.csv", "Garden City Palace,Cairo,,,,4"));
        var second = await Ingestion.DropAsync(IngestionKind.Hotels, Csv("new-hotels.csv", "Nile Corniche Grand,Cairo,,,,5"));

        Assert.Equal(["new-hotels.csv", "new-hotels-2.csv"], [first.Value, second.Value]);
        Assert.Contains("Nile Corniche Grand", await File.ReadAllTextAsync(Path.Combine(_db.InboxFolder, "new-hotels-2.csv"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
        // Two files saved a moment apart can share a modification time, so the order of the list isn't the point here.
        var history = await Ingestion.GetHistoryAsync(IngestionKind.Hotels);
        Assert.Equal(["new-hotels-2.csv", "new-hotels.csv"], history.Waiting.Select(file => file.Name).Order(StringComparer.Ordinal));
        Assert.Empty((await Ingestion.GetHistoryAsync(IngestionKind.Participants)).Waiting);
    }

    [Fact]
    public async Task Keeps_a_dropped_file_inside_the_watch_folder_whatever_it_is_called()
    {
        var dropped = await Ingestion.DropAsync(IngestionKind.Hotels, Csv(@"..\..\windows\hotels.csv", "Garden City Palace,Cairo,,,,4"));

        Assert.Equal("hotels.csv", dropped.Value);
        Assert.True(File.Exists(Path.Combine(_db.InboxFolder, "hotels.csv")));
    }

    [Theory]
    [InlineData("hotels.txt", Header + "Garden City Palace,Cairo,,,,4", "isn't a CSV file")]
    [InlineData("hotels.csv", Header, "no hotels")]
    [InlineData("hotels.csv", "Hotel;Town\nGarden City Palace;Cairo", "")]
    public async Task Refuses_a_file_the_package_could_not_load(string name, string content, string expected)
    {
        var dropped = await Ingestion.DropAsync(IngestionKind.Hotels, new ImportFile(name, new MemoryStream(Encoding.UTF8.GetBytes(content))));

        Assert.Equal(ErrorKind.Validation, dropped.Error?.Kind);
        Assert.Contains(expected, dropped.Error!.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_db.InboxFolder) && Directory.EnumerateFiles(_db.InboxFolder).Any());
    }

    [Fact]
    public async Task Reads_back_what_ssis_logged_one_file_and_run_at_a_time_newest_first()
    {
        var morning = new DateTime(2026, 11, 8, 7, 0, 0, DateTimeKind.Utc);
        var noon = morning.AddHours(5);
        await using (var context = _db.CreateContext())
        {
            context.EtlImportLogs.AddRange(
                new EtlImportLog("hilton-cairo.csv", "Hilton Cairo", morning, EtlImportStatus.Skipped),
                new EtlImportLog("garden-city.csv", "Garden City Palace", morning, EtlImportStatus.Inserted),
                new EtlImportLog("garden-city.csv", null, morning, EtlImportStatus.Rejected),
                new EtlImportLog("garden-city.csv", "Garden City Palace", noon, EtlImportStatus.Skipped));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var files = (await Ingestion.GetHistoryAsync(IngestionKind.Hotels)).Files;

        Assert.Equal(
            [("garden-city.csv", noon), ("garden-city.csv", morning), ("hilton-cairo.csv", morning)],
            files.Select(file => (file.FileName, file.ProcessedAtUtc)));
        Assert.Equal((0, 1, 0), (files[0].Count(EtlImportStatus.Inserted), files[0].Count(EtlImportStatus.Skipped), files[0].Count(EtlImportStatus.Rejected)));
        var morningRun = Assert.Single(files, file => file.FileName == "garden-city.csv" && file.ProcessedAtUtc == morning);
        Assert.Equal((1, 0, 1), (morningRun.Count(EtlImportStatus.Inserted), morningRun.Count(EtlImportStatus.Skipped), morningRun.Count(EtlImportStatus.Rejected)));
    }

    [Fact]
    public async Task Drops_a_participant_file_with_windows_line_endings_into_its_own_folder()
    {
        var dropped = await Ingestion.DropAsync(IngestionKind.Participants, new ImportFile(
            "people.csv",
            new MemoryStream(Encoding.UTF8.GetBytes(ParticipantHeader + "Investor,Beltone,+20 100 555 0199,,,Finance,2026-11-08,13:00,16:00\n"))));

        Assert.Equal("people.csv", dropped.Value);
        var saved = await File.ReadAllTextAsync(Path.Combine(_db.ParticipantInboxFolder, "people.csv"), TestContext.Current.CancellationToken);
        Assert.Equal(ParticipantHeader.Replace("\n", "\r\n", StringComparison.Ordinal) + "Investor,Beltone,+20 100 555 0199,,,Finance,2026-11-08,13:00,16:00\r\n", saved);
        Assert.Equal(["people.csv"], (await Ingestion.GetHistoryAsync(IngestionKind.Participants)).Waiting.Select(file => file.Name));
        Assert.Empty((await Ingestion.GetHistoryAsync(IngestionKind.Hotels)).Waiting);
    }

    [Theory]
    [InlineData("Name,Role,Mobile,Email,Website,Sector,Day,From,To\nCIB,Investor,1,,,Finance,2026-11-08,13:00,16:00", "in this order")]
    [InlineData("Role,Name,Mobile,Email,Website,Sector,Day,From,To\n", "no rows")]
    [InlineData("Role,Name,Mobile,Email,Website,Sector,Day,From,To\nInvestor,CIB, Inc,+201005550101,,,Finance,2026-11-08,13:00,16:00", "has 10 values instead of 9")]
    [InlineData("Name,City\nHilton,Cairo", "needs exactly these columns")]
    public async Task Refuses_a_participant_file_the_package_would_read_wrongly(string content, string expected)
    {
        var dropped = await Ingestion.DropAsync(IngestionKind.Participants, new ImportFile("people.csv", new MemoryStream(Encoding.UTF8.GetBytes(content))));

        Assert.Equal(ErrorKind.Validation, dropped.Error?.Kind);
        Assert.Contains(expected, dropped.Error!.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_db.ParticipantInboxFolder));
    }

    [Fact]
    public async Task Each_import_reads_back_only_its_own_log_rows_with_the_reasons()
    {
        var run = new DateTime(2026, 11, 8, 9, 0, 0, DateTimeKind.Utc);
        await using (var context = _db.CreateContext())
        {
            context.EtlImportLogs.AddRange(
                new EtlImportLog("hotels.csv", "Hilton Cairo", run, EtlImportStatus.Inserted),
                new EtlImportLog("people.csv", EtlRecordType.Investor, "Beltone", run, EtlImportStatus.Inserted, "New, with Finance on Sun 8 Nov, 1:00 PM – 4:00 PM"),
                new EtlImportLog("people.csv", EtlRecordType.Participant, "Acme", run, EtlImportStatus.Rejected, "The role must be Investor or Presenter."));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var hotels = Assert.Single((await Ingestion.GetHistoryAsync(IngestionKind.Hotels)).Files);
        var people = Assert.Single((await Ingestion.GetHistoryAsync(IngestionKind.Participants)).Files);

        Assert.Equal(("hotels.csv", "Hilton Cairo"), (hotels.FileName, Assert.Single(hotels.Rows).Name));
        Assert.Equal(
            [
                new IngestedRow("Beltone", EtlImportStatus.Inserted, EtlRecordType.Investor, "New, with Finance on Sun 8 Nov, 1:00 PM – 4:00 PM"),
                new IngestedRow("Acme", EtlImportStatus.Rejected, EtlRecordType.Participant, "The role must be Investor or Presenter."),
            ],
            people.Rows);
    }

    private const string ParticipantHeader = "Role,Name,Mobile,Email,Website,Sector,Day,From,To\n";

    private static ImportFile Csv(string name, params string[] lines) =>
        new(name, new MemoryStream(Encoding.UTF8.GetBytes(Header + string.Join('\n', lines))));
}
