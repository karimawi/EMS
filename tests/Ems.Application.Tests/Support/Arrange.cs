using Ems.Application.Hotels;
using Ems.Application.Participants;
using Ems.Domain.Participants;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Tests.Support;

/// <summary>Helpers that set up data through the public services, the same way the UI does it.</summary>
internal static class Arrange
{
    public static TimeOnly At(int hour, int minute = 0) => new(hour, minute);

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
            await hotels.AddSlotsAsync(roomId, [.. slotHours.Select(hour => At(hour))]);
        }

        return roomId;
    }

    public static async Task<int> SlotIdAsync(this TestDatabase db, int roomId, int hour)
    {
        await using var context = db.CreateContext();
        var start = At(hour);
        return await context.RoomSlots
            .Where(slot => slot.ConferenceRoomId == roomId && slot.StartTime == start)
            .Select(slot => slot.Id)
            .SingleAsync();
    }

    public static AvailabilityInput Window(int sectorId, int fromHour, int toHour) =>
        new() { SectorId = sectorId, Start = At(fromHour), End = At(toHour) };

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
