using Ems.Application.Common;
using Ems.Domain.Hotels;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Infrastructure.Persistence.Seeding;

/// <summary>
/// Seeds a realistic three-day Egyptian investment conference (08/11/2026 – 10/11/2026) across Cairo and Alexandria
/// hotels, institutional investors, and presenters. Pre-books nine confirmed meetings while leaving open capacity
/// for manual matchmaking and Kuhn's auto-scheduling engine.
/// </summary>
internal static class SampleData
{
    private static readonly DateOnly DefaultStartDay = new(2026, 11, 8);

    private static readonly HotelSeed[] Hotels =
    [
        new(
            "Hilton Cairo Grand Nile",
            "Cairo",
            "Corniche El Nil, Garden City, Cairo",
            "+20 2 23651234",
            "caihc_info@hilton.com",
            5,
            "https://www.hilton.com",
            [
                Room("Nile Ballroom 1", 120,
                    DaySlots(0, 9, 10, 13, 14, 15),
                    DaySlots(1, 9, 10, 13, 14, 15)),
                Room("Cleopatra Boardroom", 20,
                    DaySlots(0, 10, 11, 13, 14, 16),
                    DaySlots(1, 10, 11, 13, 14, 16)),
            ]),
        new(
            "Four Seasons Hotel Cairo at Nile Plaza",
            "Cairo",
            "1089 Corniche El Nil, Garden City, Cairo",
            "+20 2 27917000",
            "res.cairo@fourseasons.com",
            5,
            "https://www.fourseasons.com",
            [
                Room("Plaza Executive Suite A", 16,
                    DaySlots(0, 9, 11, 12, 14, 15),
                    DaySlots(1, 9, 11, 12, 14, 15)),
                Room("Gardenia Room B", 24,
                    DaySlots(0, 9, 10, 11, 13, 14),
                    DaySlots(1, 9, 10, 11, 13, 14)),
            ]),
        new(
            "The Nile Ritz-Carlton, Cairo",
            "Cairo",
            "1113 Corniche El Nil, Ismailia, Downtown, Cairo",
            "+20 2 25778080",
            "rc.cairz.leads@ritzcarlton.com",
            5,
            "https://www.ritzcarlton.com",
            [
                Room("Qasr El Nil Hall 1", 80,
                    DaySlots(0, 10, 11, 13, 15),
                    DaySlots(1, 10, 11, 13, 15)),
                Room("Al Qahira Room 2", 18,
                    DaySlots(0, 10, 12, 13, 14, 15),
                    DaySlots(1, 10, 12, 13, 14, 15)),
            ]),
        new(
            "Novotel Cairo El Borg",
            "Cairo",
            "3 Saray El Gezira Street, Zamalek, Cairo",
            "+20 2 27356718",
            "h6600@accor.com",
            4,
            "https://all.accor.com",
            [
                Room("Zamalek Meeting Room 1", 14,
                    DaySlots(0, 9, 10, 11, 15, 16),
                    DaySlots(1, 9, 10, 11, 15, 16)),
            ]),
        new(
            "Four Seasons Hotel Alexandria at San Stefano",
            "Alexandria",
            "399 El Geish Road, San Stefano, Alexandria",
            "+20 3 5818000",
            "res.alexandria@fourseasons.com",
            5,
            "https://www.fourseasons.com",
            [
                Room("Mediterranean Salon 1", 60,
                    DaySlots(2, 9, 10, 11, 13, 14)),
                Room("San Stefano Boardroom", 16,
                    DaySlots(2, 10, 11, 13, 14, 15)),
            ]),
        new(
            "Hilton Alexandria Corniche",
            "Alexandria",
            "544 El Geish Road, Sidi Bishr, Alexandria",
            "+20 3 5490935",
            "alyco_hotel@hilton.com",
            5,
            "https://www.hilton.com",
            [
                Room("Pharos Conference Room 1", 40,
                    DaySlots(2, 10, 11, 13, 14, 15)),
                Room("Montaza Room 2", 18,
                    DaySlots(2, 9, 10, 12, 14, 16)),
            ]),
        new(
            "Steigenberger Cecil Hotel Alexandria",
            "Alexandria",
            "16 Saad Zaghloul Square, Raml Station, Alexandria",
            "+20 3 4877173",
            "info.cecil-alexandria@steigenberger.com",
            4,
            "https://hrewards.com",
            [
                Room("Saad Zaghloul Suite", 20,
                    DaySlots(2, 9, 11, 12, 14, 16)),
                Room("Lawrence Room", 12,
                    DaySlots(2, 10, 11, 13, 15)),
            ]),
        new(
            "Windsor Palace Hotel Alexandria",
            "Alexandria",
            "17 El Shohada Street, Raml Station, Alexandria",
            "+20 3 4808700",
            "info@paradiseinn.com",
            4,
            "https://www.paradiseinn.com",
            [
                Room("Victoria Hall", 30,
                    DaySlots(2, 10, 11, 13, 15)),
            ]),
    ];

    private static readonly ParticipantSeed[] Investors =
    [
        new(
            "Commercial International Bank (CIB)",
            "+20 2 35679700",
            "investor.relations@cibeg.com",
            "https://www.cibeg.com",
            [
                new("Finance", 9, 12, Day: 0),
                new("Restaurants", 13, 16, Day: 0),
                new("IT", 10, 13, Day: 1),
                new("Real Estate", 13, 16, Day: 1),
                new("Retail", 10, 14, Day: 2),
            ]),
        new(
            "EFG Hermes (EFG Holding)",
            "+20 2 35356499",
            "investor-relations@efgholding.com",
            "https://www.efgholding.com",
            [
                new("Finance", 9, 12, Day: 0),
                new("Real Estate", 13, 16, Day: 0),
                new("Retail", 9, 12, Day: 1),
                new("Healthcare", 13, 16, Day: 1),
                new("Finance", 9, 12, Day: 2),
                new("IT", 13, 16, Day: 2),
            ]),
        new(
            "Algebra Ventures",
            "+20 2 27928205",
            "info@algebraventures.com",
            "https://algebraventures.com",
            [
                new("IT", 10, 14, Day: 0),
                new("Restaurants", 14, 17, Day: 0),
                new("Finance", 9, 12, Day: 1),
                new("Retail", 13, 16, Day: 1),
                new("IT", 10, 15, Day: 2),
            ]),
        new(
            "Sawari Ventures",
            "+20 2 27364007",
            "info@sawariventures.com",
            "https://sawariventures.com",
            [
                new("Finance", 10, 13, Day: 0),
                new("Healthcare", 14, 17, Day: 0),
                new("IT", 9, 12, Day: 1),
                new("Restaurants", 13, 16, Day: 1),
                new("Healthcare", 9, 12, Day: 2),
            ]),
        new(
            "Lorax Capital Partners",
            "+20 2 27929892",
            "info@loraxcapitalpartners.com",
            "https://www.loraxcapitalpartners.com",
            [
                new("Retail", 9, 12, Day: 0),
                new("Restaurants", 13, 15, Day: 0),
                new("Finance", 12, 16, Day: 1),
                new("Real Estate", 10, 14, Day: 2),
            ]),
        new(
            "B Investments Holding",
            "+20 2 27926890",
            "ir@binvestmentsegypt.com",
            "https://binvestmentsegypt.com",
            [
                new("Healthcare", 9, 12, Day: 0),
                new("Real Estate", 13, 16, Day: 0),
                new("Restaurants", 9, 12, Day: 1),
                new("Retail", 11, 15, Day: 2),
                new("Finance", 14, 17, Day: 2),
            ]),
        new(
            "Banque Misr",
            "+20 2 23912150",
            "BM19888@banquemisr.com",
            "https://www.banquemisr.com",
            [
                new("Real Estate", 9, 12, Day: 0),
                new("Finance", 13, 16, Day: 0),
                new("Retail", 10, 14, Day: 1),
                new("Real Estate", 9, 12, Day: 2),
                new("Restaurants", 13, 16, Day: 2),
            ]),
        new(
            "A15",
            "+20 2 27963405",
            "hello@a15.com",
            "https://a15.com",
            [
                new("IT", 9, 12, Day: 0),
                new("Retail", 13, 16, Day: 0),
                new("IT", 13, 17, Day: 1),
                new("IT", 9, 12, Day: 2),
                new("Restaurants", 13, 15, Day: 2),
            ]),
    ];

    private static readonly ParticipantSeed[] Presenters =
    [
        new(
            "Talabat (Otlob)",
            "+20 2 25879900",
            "customercare@talabat.com",
            "https://www.talabat.com",
            [
                new("Restaurants", 9, 16, Day: 0),
                new("Retail", 9, 12, Day: 1),
                new("Restaurants", 12, 16, Day: 1),
                new("Restaurants", 13, 16, Day: 2),
            ]),
        new(
            "Fawry",
            "+20 2 35357200",
            "investors@fawry.com",
            "https://www.fawry.com",
            [
                new("Finance", 9, 15, Day: 0),
                new("Finance", 9, 14, Day: 1),
                new("IT", 10, 13, Day: 1),
                new("Finance", 9, 12, Day: 2),
            ]),
        new(
            "Paymob",
            "+20 2 27954006",
            "support@paymob.com",
            "https://paymob.com",
            [
                new("IT", 9, 12, Day: 0),
                new("Finance", 10, 16, Day: 0),
                new("Finance", 11, 16, Day: 1),
                new("IT", 10, 13, Day: 2),
                new("Finance", 13, 17, Day: 2),
            ]),
        new(
            "Breadfast",
            "+20 2 25175450",
            "support@breadfast.com",
            "https://www.breadfast.com",
            [
                new("Retail", 9, 15, Day: 0),
                new("Restaurants", 13, 17, Day: 0),
                new("Retail", 10, 16, Day: 1),
                new("Retail", 10, 15, Day: 2),
            ]),
        new(
            "SODIC",
            "+20 2 38270300",
            "ir@sodic.com",
            "https://sodic.com",
            [
                new("Real Estate", 9, 16, Day: 0),
                new("Real Estate", 12, 16, Day: 1),
                new("Real Estate", 9, 14, Day: 2),
            ]),
        new(
            "Palm Hills Developments",
            "+20 2 35351200",
            "ir@palmhillsdevelopments.com",
            "https://www.palmhillsdevelopments.com",
            [
                new("Real Estate", 12, 16, Day: 0),
                new("Real Estate", 13, 16, Day: 1),
                new("Real Estate", 10, 14, Day: 2),
            ]),
        new(
            "Vezeeta",
            "+20 2 25983999",
            "customercare@vezeeta.com",
            "https://www.vezeeta.com",
            [
                new("Healthcare", 9, 16, Day: 0),
                new("IT", 9, 12, Day: 1),
                new("Healthcare", 13, 16, Day: 1),
                new("Healthcare", 9, 12, Day: 2),
            ]),
        new(
            "Instabug",
            "+20 2 38271600",
            "support@instabug.com",
            "https://www.instabug.com",
            [
                new("IT", 9, 14, Day: 0),
                new("IT", 9, 16, Day: 1),
                new("IT", 9, 16, Day: 2),
            ]),
        new(
            "Gourmet Egypt",
            "+20 2 26179000",
            "info@gourmetegypt.com",
            "https://gourmetegypt.com",
            [
                new("Restaurants", 13, 16, Day: 0),
                new("Restaurants", 9, 15, Day: 1),
                new("Retail", 11, 14, Day: 2),
                new("Restaurants", 13, 16, Day: 2),
            ]),
        new(
            "B.TECH",
            "+20 2 23480700",
            "ir@btech.com",
            "https://btech.com",
            [
                new("Retail", 9, 16, Day: 0),
                new("Retail", 9, 15, Day: 1),
                new("Finance", 12, 15, Day: 1),
                new("Retail", 10, 15, Day: 2),
            ]),
    ];

    private static readonly MeetingSeed[] Meetings =
    [
        // Day 0 — Sunday 08/11/2026 (Cairo)
        new("Commercial International Bank (CIB)", "Talabat (Otlob)", "Restaurants", "Hilton Cairo Grand Nile", "Nile Ballroom 1", 13, Day: 0),
        new("EFG Hermes (EFG Holding)", "Fawry", "Finance", "Four Seasons Hotel Cairo at Nile Plaza", "Plaza Executive Suite A", 9, Day: 0),
        new("Algebra Ventures", "Instabug", "IT", "The Nile Ritz-Carlton, Cairo", "Qasr El Nil Hall 1", 10, Day: 0),

        // Day 1 — Monday 09/11/2026 (Cairo)
        new("Banque Misr", "B.TECH", "Retail", "Novotel Cairo El Borg", "Zamalek Meeting Room 1", 10, Day: 1),
        new("Commercial International Bank (CIB)", "SODIC", "Real Estate", "Four Seasons Hotel Cairo at Nile Plaza", "Gardenia Room B", 13, Day: 1),
        new("EFG Hermes (EFG Holding)", "Vezeeta", "Healthcare", "The Nile Ritz-Carlton, Cairo", "Al Qahira Room 2", 14, Day: 1),

        // Day 2 — Tuesday 10/11/2026 (Alexandria)
        new("Lorax Capital Partners", "Palm Hills Developments", "Real Estate", "Hilton Alexandria Corniche", "Pharos Conference Room 1", 10, Day: 2),
        new("B Investments Holding", "Breadfast", "Retail", "Four Seasons Hotel Alexandria at San Stefano", "Mediterranean Salon 1", 11, Day: 2),
        new("EFG Hermes (EFG Holding)", "Instabug", "IT", "Steigenberger Cecil Hotel Alexandria", "Saad Zaghloul Suite", 14, Day: 2),
    ];

    /// <summary>
    /// Seeds the three-day conference starting on 08/11/2026 unless the database already contains hotels or participants.
    /// </summary>
    /// <returns><see langword="true"/> if sample data was inserted.</returns>
    public static async Task<bool> SeedAsync(EmsDbContext db, DateOnly firstDay, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (await db.Hotels.AnyAsync(cancellationToken)
            || await db.Investors.AnyAsync(cancellationToken)
            || await db.Presenters.AnyAsync(cancellationToken))
        {
            return false;
        }

        // Anchor the 3-day conference to 08/11/2026, 09/11/2026, and 10/11/2026.
        var eventStartDay = DefaultStartDay;

        var sectorIds = await db.Sectors.ToDictionaryAsync(sector => sector.Name, sector => sector.Id, cancellationToken);

        var hotels = Hotels.Select(seed => BuildHotel(seed, eventStartDay)).ToList();
        var investors = Investors.Select(seed => BuildParticipant<Investor>(seed, eventStartDay, sectorIds)).ToList();
        var presenters = Presenters.Select(seed => BuildParticipant<Presenter>(seed, eventStartDay, sectorIds)).ToList();

        db.Hotels.AddRange(hotels);
        db.Investors.AddRange(investors);
        db.Presenters.AddRange(presenters);
        await db.SaveChangesAsync(cancellationToken);

        foreach (var meeting in Meetings)
        {
            var slot = hotels.Single(hotel => hotel.Name == meeting.Hotel)
                .Rooms.Single(room => room.Name == meeting.Room)
                .Slots.Single(slot => slot.Date == eventStartDay.AddDays(meeting.Day) && slot.StartTime == new TimeOnly(meeting.Hour, 0));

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

    private static Hotel BuildHotel(HotelSeed seed, DateOnly firstDay)
    {
        var hotel = new Hotel(
            seed.Name,
            seed.City,
            seed.Address,
            PhoneRules.Normalize(seed.Phone, PhoneRules.DefaultRegion),
            seed.Email,
            seed.Stars,
            website: seed.Website);

        foreach (var roomSeed in seed.Rooms)
        {
            var room = hotel.AddRoom(roomSeed.Name, roomSeed.Capacity);
            foreach (var daySchedule in roomSeed.DaySchedules)
            {
                var date = firstDay.AddDays(daySchedule.Day);
                foreach (var hour in daySchedule.StartHours)
                {
                    room.AddSlot(date, new TimeOnly(hour, 0));
                }
            }
        }

        return hotel;
    }

    private static TParticipant BuildParticipant<TParticipant>(ParticipantSeed seed, DateOnly firstDay, Dictionary<string, int> sectorIds)
        where TParticipant : Participant, IParticipantRole<TParticipant>
    {
        var participant = TParticipant.Create(
            seed.Name,
            PhoneRules.Normalize(seed.Mobile, PhoneRules.DefaultRegion)!,
            seed.Email,
            website: seed.Website);

        participant.SetAvailability(
            seed.Windows.Select(window => new SectorWindow(
                sectorIds[window.Sector],
                new TimeRange(firstDay.AddDays(window.Day), new TimeOnly(window.FromHour, 0), new TimeOnly(window.ToHour, 0)))),
            confirmedMeetings: []);

        return participant;
    }

    private static RoomSeed Room(string name, int capacity, params DaySlotSeed[] daySchedules) =>
        new(name, capacity, daySchedules);

    private static DaySlotSeed DaySlots(int day, params int[] startHours) =>
        new(day, startHours);

    private sealed record HotelSeed(
        string Name,
        string City,
        string Address,
        string Phone,
        string Email,
        int Stars,
        string Website,
        RoomSeed[] Rooms);

    private sealed record RoomSeed(string Name, int Capacity, DaySlotSeed[] DaySchedules);

    private sealed record DaySlotSeed(int Day, int[] StartHours);

    private sealed record ParticipantSeed(
        string Name,
        string Mobile,
        string Email,
        string Website,
        WindowSeed[] Windows);

    private sealed record WindowSeed(string Sector, int FromHour, int ToHour, int Day = 0);

    private sealed record MeetingSeed(
        string Investor,
        string Presenter,
        string Sector,
        string Hotel,
        string Room,
        int Hour,
        string? CancellationReason = null,
        int Day = 0);
}
