using Ems.Domain.Scheduling;

namespace Ems.Domain.Tests;

/// <summary>Sector ids and agenda helpers that the scheduling tests share.</summary>
internal static class Agendas
{
    public const int Finance = 1;
    public const int IT = 2;
    public const int Restaurants = 3;
    public const int RealEstate = 4;

    public static ParticipantAgenda Open(int id, params SectorWindow[] windows) => new(id, windows, []);

    public static ParticipantAgenda Booked(int id, SectorWindow[] windows, params BookedMeeting[] meetings) => new(id, windows, meetings);

    public static SectorWindow Window(int sectorId, int fromHour, int toHour) => new(sectorId, Clock.Between(fromHour, toHour));

    /// <summary>The investor from the brief, CIB, who's open to four sectors between 1 PM and 4 PM.</summary>
    public static ParticipantAgenda Cib(int id = 100, params BookedMeeting[] meetings) =>
        Booked(id, [Window(Finance, 13, 16), Window(IT, 13, 16), Window(Restaurants, 13, 16), Window(RealEstate, 13, 16)], meetings);

    /// <summary>The presenter from the brief, Oltob, a restaurant company that's free from 8 AM to 4 PM.</summary>
    public static ParticipantAgenda Oltob(int id = 200, params BookedMeeting[] meetings) =>
        Booked(id, [Window(Restaurants, 8, 16)], meetings);
}
