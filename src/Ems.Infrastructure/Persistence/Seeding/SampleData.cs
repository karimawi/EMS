using Ems.Domain.Hotels;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence.Seeding;

/// <summary>
/// A small but realistic investor forum, built around the examples in the brief (Hilton's rooms, CIB and Oltob).
/// A few participants are left without meetings, so matching and auto-scheduling have something to do.
/// </summary>
internal static class SampleData
{
    private static readonly HotelSeed[] Hotels =
    [
        new("Hilton Cairo", "Cairo", "Corniche El Nil, Downtown", "+20 2 2555 0101", "events@hilton-cairo.example", 5,
            [Room("Conference Room 1", 20, 13, 14, 15), Room("Conference Room 2", 12, 13, 15)]),
        new("Grand Nile Tower", "Cairo", "Garden City, Corniche El Nil", "+20 2 2555 0202", "meetings@grandnile.example", 5,
            [Room("Nile Ballroom", 120, 9, 10, 11, 12, 13, 14, 15, 16), Room("Executive Boardroom", 14, 10, 11, 12, 13)]),
        new("Zamalek Pearl Hotel", "Cairo", "26th of July Street, Zamalek", "+20 2 2555 0303", "sales@zamalekpearl.example", 4,
            [Room("Lotus Room", 10, 11, 12, 13, 14, 15), Room("Papyrus Room", 8, 16, 17, 18, 19)]),
        new("Pyramids View Resort", "Giza", "Alexandria Desert Road", "+20 2 2555 0404", "events@pyramidsview.example", 5,
            [Room("Khufu Hall", 40, 8, 9, 10, 11)]),
    ];

    private static readonly ParticipantSeed[] Investors =
    [
        new("CIB", "+20 100 555 0101", "investments@cib.example",
            [new("Finance", 13, 16), new("IT", 13, 16), new("Restaurants", 13, 16), new("Real Estate", 13, 16)]),
        new("Nile Capital Partners", "+20 100 555 0102", "deals@nilecapital.example",
            [new("Finance", 10, 13), new("Retail", 16, 20)]),
        new("Delta Angels Network", "+20 100 555 0103", "hello@deltaangels.example",
            [new("FinTech", 9, 12), new("Healthcare", 9, 12), new("Education", 13, 17)]),
        new("Sphinx Growth Fund", "+20 100 555 0104", "ir@sphinxgrowth.example",
            [new("Real Estate", 11, 17), new("Energy", 11, 17), new("Tourism", 14, 18)]),
        new("Cairo Tech Ventures", "+20 100 555 0105", "pitch@cairotech.example",
            [new("IT", 9, 17), new("Telecom", 9, 17), new("FinTech", 13, 17)]),
        new("Alexandria Family Office", "+20 100 555 0106", "office@alexfamily.example",
            [new("Manufacturing", 10, 14), new("Logistics", 10, 14), new("Agriculture", 14, 18)]),
    ];

    private static readonly ParticipantSeed[] Presenters =
    [
        new("Oltob", "+20 122 555 0201", "founders@oltob.example", [new("Restaurants", 8, 16)]),
        new("Souq Basket", "+20 122 555 0202", "team@souqbasket.example", [new("Retail", 16, 20), new("Finance", 10, 13)]),
        new("PayNile", "+20 122 555 0203", "ceo@paynile.example", [new("FinTech", 9, 15), new("Finance", 9, 15)]),
        new("MediLink Health", "+20 122 555 0204", "hi@medilink.example", [new("Healthcare", 9, 13)]),
        new("SolarNile Energy", "+20 122 555 0205", "invest@solarnile.example", [new("Energy", 12, 17)]),
        new("Bayt Realty", "+20 122 555 0206", "founders@bayt.example", [new("Real Estate", 13, 17)]),
        new("CodeCraft Labs", "+20 122 555 0207", "hello@codecraft.example", [new("IT", 10, 16)]),
        new("Tadweer Recycling", "+20 122 555 0208", "team@tadweer.example", [new("Manufacturing", 10, 13), new("Logistics", 10, 13)]),
        new("Kemet Tours", "+20 122 555 0209", "ceo@kemettours.example", [new("Tourism", 14, 18)]),
        new("Fasla Logistics", "+20 122 555 0210", "ops@fasla.example", [new("Logistics", 11, 15)]),
        new("Madrasa Online", "+20 122 555 0211", "team@madrasa.example", [new("Education", 13, 17)]),
    ];

    private static readonly MeetingSeed[] Meetings =
    [
        new("CIB", "Oltob", "Restaurants", "Hilton Cairo", "Conference Room 1", 13),
        new("CIB", "CodeCraft Labs", "IT", "Hilton Cairo", "Conference Room 1", 14),
        new("Nile Capital Partners", "PayNile", "Finance", "Grand Nile Tower", "Executive Boardroom", 11),
        new("Delta Angels Network", "MediLink Health", "Healthcare", "Grand Nile Tower", "Nile Ballroom", 10),
        new("Sphinx Growth Fund", "SolarNile Energy", "Energy", "Grand Nile Tower", "Nile Ballroom", 13),
        new("Nile Capital Partners", "Souq Basket", "Retail", "Zamalek Pearl Hotel", "Papyrus Room", 17),
        new("Cairo Tech Ventures", "CodeCraft Labs", "IT", "Grand Nile Tower", "Nile Ballroom", 11, "Investor asked for an afternoon slot."),
    ];

    /// <summary>Seeds the sample event, unless the database already has hotels or participants in it.</summary>
    /// <returns><see langword="true"/> if it added anything.</returns>
    public static async Task<bool> SeedAsync(EmsDbContext db, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (await db.Hotels.AnyAsync(cancellationToken)
            || await db.Investors.AnyAsync(cancellationToken)
            || await db.Presenters.AnyAsync(cancellationToken))
        {
            return false;
        }

        var sectorIds = await db.Sectors.ToDictionaryAsync(sector => sector.Name, sector => sector.Id, cancellationToken);

        var hotels = Hotels.Select(BuildHotel).ToList();
        var investors = Investors.Select(seed => BuildParticipant<Investor>(seed, sectorIds)).ToList();
        var presenters = Presenters.Select(seed => BuildParticipant<Presenter>(seed, sectorIds)).ToList();

        db.Hotels.AddRange(hotels);
        db.Investors.AddRange(investors);
        db.Presenters.AddRange(presenters);
        await db.SaveChangesAsync(cancellationToken);

        foreach (var meeting in Meetings)
        {
            var slot = hotels.Single(hotel => hotel.Name == meeting.Hotel)
                .Rooms.Single(room => room.Name == meeting.Room)
                .Slots.Single(slot => slot.StartTime == new TimeOnly(meeting.Hour, 0));

            var reservation = Reservation.Confirm(
                investors.Single(investor => investor.Name == meeting.Investor),
                presenters.Single(presenter => presenter.Name == meeting.Presenter),
                slot,
                sectorIds[meeting.Sector],
                notes: null,
                nowUtc);

            if (meeting.CancellationReason is not null)
            {
                reservation.Cancel(meeting.CancellationReason, nowUtc);
            }

            db.Reservations.Add(reservation);
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static Hotel BuildHotel(HotelSeed seed)
    {
        var hotel = new Hotel(seed.Name, seed.City, seed.Address, seed.Phone, seed.Email, seed.Stars);
        foreach (var roomSeed in seed.Rooms)
        {
            var room = hotel.AddRoom(roomSeed.Name, roomSeed.Capacity);
            foreach (var hour in roomSeed.StartHours)
            {
                room.AddSlot(new TimeOnly(hour, 0));
            }
        }

        return hotel;
    }

    private static TParticipant BuildParticipant<TParticipant>(ParticipantSeed seed, Dictionary<string, int> sectorIds)
        where TParticipant : Participant, IParticipantRole<TParticipant>
    {
        var participant = TParticipant.Create(seed.Name, seed.Mobile, seed.Email, website: null);
        participant.SetAvailability(
            seed.Windows.Select(window => new SectorWindow(
                sectorIds[window.Sector], new TimeRange(new TimeOnly(window.FromHour, 0), new TimeOnly(window.ToHour, 0)))),
            confirmedMeetings: []);
        return participant;
    }

    private static RoomSeed Room(string name, int capacity, params int[] startHours) => new(name, capacity, startHours);

    private sealed record HotelSeed(string Name, string City, string Address, string Phone, string Email, int Stars, RoomSeed[] Rooms);

    private sealed record RoomSeed(string Name, int Capacity, int[] StartHours);

    private sealed record ParticipantSeed(string Name, string Mobile, string Email, WindowSeed[] Windows);

    private sealed record WindowSeed(string Sector, int FromHour, int ToHour);

    private sealed record MeetingSeed(
        string Investor, string Presenter, string Sector, string Hotel, string Room, int Hour, string? CancellationReason = null);
}
