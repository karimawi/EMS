using Ems.Application.Hotels;
using Ems.Application.Participants;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Tests.Support;

/// <summary>Helpers that set up data through the public services, the same way the UI does it.</summary>
internal static class Arrange
{
    /// <summary>The test event's first day. Slots and hours go on it unless a test says otherwise.</summary>
    public static readonly DateOnly Day = TestDatabase.EventDay;

    /// <summary>The day after <see cref="Day"/>, for tests about several days.</summary>
    public static readonly DateOnly NextDay = Day.AddDays(1);

    public static TimeOnly At(int hour, int minute = 0) => new(hour, minute);

    /// <summary>From one whole hour to another, on <paramref name="day"/> or the event's first day.</summary>
    public static TimeRange Hours(int fromHour, int toHour, DateOnly? day = null) => new(day ?? Day, At(fromHour), At(toHour));

    public static async Task<IReadOnlyDictionary<string, int>> SectorsAsync(this TestDatabase db)
    {
        await using var context = db.CreateContext();
        return await context.Sectors.ToDictionaryAsync(sector => sector.Name, sector => sector.Id);
    }

    public static async Task<int> HotelAsync(this TestDatabase db, string name, string city = "Cairo")
    {
        var created = await db.Get<IHotelService>().CreateAsync(new HotelInput { Name = name, City = city });
        return created.Value;
    }

    public static async Task<int> RoomAsync(this TestDatabase db, int hotelId, string name, params int[] slotHours)
    {
        var hotels = db.Get<IHotelService>();
        var roomId = (await hotels.AddRoomAsync(hotelId, new RoomInput { Name = name, Capacity = 10 })).Value;
        if (slotHours.Length > 0)
        {
            await hotels.AddSlotsAsync(roomId, [Day], [.. slotHours.Select(hour => At(hour))]);
        }

        return roomId;
    }

    /// <summary>Adds one-hour slots to a room on another day of the event.</summary>
    public static async Task SlotsAsync(this TestDatabase db, int roomId, DateOnly day, params int[] slotHours) =>
        await db.Get<IHotelService>().AddSlotsAsync(roomId, [day], [.. slotHours.Select(hour => At(hour))]);

    public static async Task<int> SlotIdAsync(this TestDatabase db, int roomId, int hour, DateOnly? day = null)
    {
        await using var context = db.CreateContext();
        var (date, start) = (day ?? Day, At(hour));
        return await context.RoomSlots
            .Where(slot => slot.ConferenceRoomId == roomId && slot.Date == date && slot.StartTime == start)
            .Select(slot => slot.Id)
            .SingleAsync();
    }

    public static AvailabilityInput Window(int sectorId, int fromHour, int toHour, DateOnly? day = null) =>
        new() { SectorId = sectorId, Day = day ?? Day, Start = At(fromHour), End = At(toHour) };

    public static ParticipantInput Person(string name, params AvailabilityInput[] windows)
    {
        var input = new ParticipantInput { Name = name, Mobile = "+20 100 555 0000" };
        input.Availability.AddRange(windows);
        return input;
    }

    public static async Task<int> InvestorAsync(this TestDatabase db, string name, params AvailabilityInput[] windows) =>
        (await db.Get<IParticipantService<Investor>>().CreateAsync(Person(name, windows))).Value;

    public static async Task<int> PresenterAsync(this TestDatabase db, string name, params AvailabilityInput[] windows) =>
        (await db.Get<IParticipantService<Presenter>>().CreateAsync(Person(name, windows))).Value;
}
