using System.Text;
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
        var first = await Ingestion.DropAsync(Csv("new-hotels.csv", "Garden City Palace,Cairo,,,,4"));
        var second = await Ingestion.DropAsync(Csv("new-hotels.csv", "Nile Corniche Grand,Cairo,,,,5"));

        Assert.Equal(["new-hotels.csv", "new-hotels-2.csv"], [first.Value, second.Value]);
        Assert.Contains("Nile Corniche Grand", await File.ReadAllTextAsync(Path.Combine(_db.InboxFolder, "new-hotels-2.csv"), TestContext.Current.CancellationToken), StringComparison.Ordinal);
        var history = await Ingestion.GetHistoryAsync();
        Assert.Equal(["new-hotels.csv", "new-hotels-2.csv"], history.Waiting.Select(file => file.Name));
    }

    [Fact]
    public async Task Keeps_a_dropped_file_inside_the_watch_folder_whatever_it_is_called()
    {
        var dropped = await Ingestion.DropAsync(Csv(@"..\..\windows\hotels.csv", "Garden City Palace,Cairo,,,,4"));

        Assert.Equal("hotels.csv", dropped.Value);
        Assert.True(File.Exists(Path.Combine(_db.InboxFolder, "hotels.csv")));
    }

    [Theory]
    [InlineData("hotels.txt", Header + "Garden City Palace,Cairo,,,,4", "isn't a CSV file")]
    [InlineData("hotels.csv", Header, "no hotels")]
    [InlineData("hotels.csv", "Hotel;Town\nGarden City Palace;Cairo", "")]
    public async Task Refuses_a_file_the_package_could_not_load(string name, string content, string expected)
    {
        var dropped = await Ingestion.DropAsync(new ImportFile(name, new MemoryStream(Encoding.UTF8.GetBytes(content))));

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

        var files = (await Ingestion.GetHistoryAsync()).Files;

        Assert.Equal(
            [("garden-city.csv", noon), ("garden-city.csv", morning), ("hilton-cairo.csv", morning)],
            files.Select(file => (file.FileName, file.ProcessedAtUtc)));
        Assert.Equal((0, 1, 0), (files[0].Count(EtlImportStatus.Inserted), files[0].Count(EtlImportStatus.Skipped), files[0].Count(EtlImportStatus.Rejected)));
        var morningRun = Assert.Single(files, file => file.FileName == "garden-city.csv" && file.ProcessedAtUtc == morning);
        Assert.Equal((1, 0, 1), (morningRun.Count(EtlImportStatus.Inserted), morningRun.Count(EtlImportStatus.Skipped), morningRun.Count(EtlImportStatus.Rejected)));
    }

    private static ImportFile Csv(string name, params string[] lines) =>
        new(name, new MemoryStream(Encoding.UTF8.GetBytes(Header + string.Join('\n', lines))));
}
