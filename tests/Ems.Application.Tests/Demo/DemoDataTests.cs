using Ems.Application.Tests.Support;
using Ems.Infrastructure.Persistence;
using Ems.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Tests.Demo;

/// <summary>ems-demo clear, load and save: the demo data put aside, brought back, and replaced.</summary>
public sealed class DemoDataTests : IAsyncLifetime
{
    private static readonly DateTime Now = new(2026, 11, 7, 18, 30, 0, DateTimeKind.Utc);

    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task Clearing_puts_everything_aside_and_loading_brings_the_saved_demo_back_as_it_was()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The demo commands are for SQL Server.");
        var cancellation = TestContext.Current.CancellationToken;
        var before = await SnapshotAsync();

        Assert.True((await RunAsync(db => DemoData.SaveAsync(db, Now, cancellation))).Succeeded);
        var cleared = await RunAsync(db => DemoData.ClearAsync(db, Now, cancellation));

        Assert.True(cleared.Succeeded);
        await using (var empty = _db.CreateContext())
        {
            Assert.False(await empty.Hotels.AnyAsync(cancellation) || await empty.Investors.AnyAsync(cancellation) || await empty.Reservations.AnyAsync(cancellation));
            Assert.Equal(SectorCatalog.Defaults.Select(sector => sector.Name).Order(), (await empty.Sectors.Select(sector => sector.Name).ToListAsync(cancellation)).Order());
            Assert.True(await DemoData.WasEmptiedAsync(empty, cancellation));
            Assert.Equal(before.Hotels.Count, await empty.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM [archive_20261107_183000].[Hotels]").SingleAsync(cancellation));
        }

        var loaded = await RunAsync(db => DemoData.LoadAsync(db, new DateOnly(2026, 11, 7), Now, cancellation));

        Assert.True(loaded.Succeeded, string.Join('\n', loaded.Lines));
        Assert.Equivalent(before, await SnapshotAsync(), strict: true);
        await using var after = _db.CreateContext();
        Assert.False(await DemoData.WasEmptiedAsync(after, cancellation));
    }

    [Fact]
    public async Task Loading_never_mixes_the_demo_into_data_already_there()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The demo commands are for SQL Server.");
        var before = await SnapshotAsync();

        var loaded = await RunAsync(db => DemoData.LoadAsync(db, new DateOnly(2026, 11, 7), Now, TestContext.Current.CancellationToken));

        Assert.False(loaded.Succeeded);
        Assert.Contains("ems-demo clear", loaded.Lines[^1], StringComparison.Ordinal);
        Assert.Equivalent(before, await SnapshotAsync(), strict: true);
    }

    [Fact]
    public async Task Without_a_saved_demo_loading_brings_the_sample_event()
    {
        Assert.SkipUnless(TestDatabase.IsSqlServer, "The demo commands are for SQL Server.");
        var cancellation = TestContext.Current.CancellationToken;
        await RunAsync(db => DemoData.ClearAsync(db, Now, cancellation));

        var loaded = await RunAsync(db => DemoData.LoadAsync(db, new DateOnly(2026, 11, 7), Now, cancellation));

        Assert.True(loaded.Succeeded);
        await using var db = _db.CreateContext();
        Assert.True(await db.Hotels.AnyAsync(cancellation) && await db.Investors.AnyAsync(cancellation) && await db.Reservations.AnyAsync(cancellation));
        Assert.DoesNotContain(await db.Hotels.Select(hotel => hotel.Name).ToListAsync(cancellation), name => name == "Hilton"); // Not the test's own data.
    }

    private async Task<DemoReport> RunAsync(Func<EmsDbContext, Task<DemoReport>> command)
    {
        await using var db = _db.CreateContext();
        return await command(db);
    }

    // Enough of every table to tell whether it came back exactly, ids included.
    private async Task<Snapshot> SnapshotAsync()
    {
        var cancellation = TestContext.Current.CancellationToken;
        await using var db = _db.CreateContext();
        return new Snapshot(
            await db.Hotels.OrderBy(hotel => hotel.Id).Select(hotel => $"{hotel.Id} {hotel.Name}").ToListAsync(cancellation),
            await db.RoomSlots.OrderBy(slot => slot.Id).Select(slot => $"{slot.Id} {slot.ConferenceRoomId} {slot.Date} {slot.StartTime}").ToListAsync(cancellation),
            await db.Investors.OrderBy(investor => investor.Id).Select(investor => $"{investor.Id} {investor.Name} {investor.Mobile}").ToListAsync(cancellation),
            await db.Presenters.OrderBy(presenter => presenter.Id).Select(presenter => $"{presenter.Id} {presenter.Name}").ToListAsync(cancellation),
            await db.Reservations.OrderBy(reservation => reservation.Id)
                .Select(reservation => $"{reservation.Id} {reservation.InvestorId} {reservation.PresenterId} {reservation.RoomSlotId} {reservation.Status}").ToListAsync(cancellation),
            await db.Sectors.OrderBy(sector => sector.Id).Select(sector => $"{sector.Id} {sector.Name}").ToListAsync(cancellation));
    }

    private sealed record Snapshot(
        List<string> Hotels, List<string> Slots, List<string> Investors, List<string> Presenters, List<string> Meetings, List<string> Sectors);
}
