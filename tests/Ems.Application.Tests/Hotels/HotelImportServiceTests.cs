using System.Text;
using Ems.Application.Hotels;
using Ems.Application.Tests.Support;

namespace Ems.Application.Tests.Hotels;

public sealed class HotelImportServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;

    private IHotelImportService Import => _db.Get<IHotelImportService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        await _db.HotelAsync("Hilton Cairo");
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Previews_each_line_with_what_will_happen_to_it()
    {
        var preview = await Import.PreviewAsync(
        [
            Csv("marriott.csv", "Name,City,Address,Phone,Email,StarRating", "\"Marriott Mena House\",Giza,\"Pyramids Rd, Giza\",+20 2 3377 3222,events@marriott.example,5"),
            Csv("hilton.csv", "name,city", "Hilton   Cairo,Cairo"),
            Csv("bad.csv", "Name,City,StarRating", "Nile Inn,Luxor,five"),
            Csv("again.csv", "Name,City", "marriott mena house,Giza"),
        ]);

        Assert.Equal(
            [ImportRowStatus.Ready, ImportRowStatus.Duplicate, ImportRowStatus.Invalid, ImportRowStatus.Duplicate],
            preview.Rows.Select(row => row.Status));
        Assert.Equal("Pyramids Rd, Giza", preview.Rows[0].Hotel.Address);
        Assert.Equal(2, preview.Rows[0].LineNumber);
        Assert.Empty(preview.FileErrors);
    }

    [Fact]
    public async Task Reports_files_that_are_not_hotel_csv_files()
    {
        var preview = await Import.PreviewAsync([Csv("people.csv", "FirstName,LastName", "Karim,Awi")]);

        Assert.Empty(preview.Rows);
        Assert.Contains("missing the column(s) Name, City", Assert.Single(preview.FileErrors), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Imports_the_ready_hotels_and_skips_names_taken_meanwhile()
    {
        var preview = await Import.PreviewAsync([Csv("hotels.csv", "Name,City", "Four Seasons Nile Plaza,Cairo", "Kempinski Nile,Cairo")]);
        await _db.HotelAsync("Kempinski Nile");

        var imported = await Import.ImportAsync([.. preview.ReadyHotels]);

        Assert.Equal(1, imported.Value);
        Assert.Equal(["Four Seasons Nile Plaza", "Hilton Cairo", "Kempinski Nile"], (await _db.Get<IHotelService>().ListAsync()).Select(hotel => hotel.Name));
    }

    private static ImportFile Csv(string name, params string[] lines) =>
        new(name, new MemoryStream(Encoding.UTF8.GetBytes(string.Join("\r\n", lines))));
}
