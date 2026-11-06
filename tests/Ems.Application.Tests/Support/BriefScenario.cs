namespace Ems.Application.Tests.Support;

/// <summary>
/// The example from the brief: Hilton's two conference rooms, CIB (Finance, IT, Restaurants and Real Estate, from
/// 1 to 4 PM) and Oltob (Restaurants, from 8 AM to 4 PM).
/// </summary>
internal sealed record BriefScenario(
    IReadOnlyDictionary<string, int> Sectors, int HiltonId, int Room1Id, int Room2Id, int CibId, int OltobId)
{
    public int Restaurants => Sectors["Restaurants"];

    public int Finance => Sectors["Finance"];

    public static async Task<BriefScenario> ArrangeAsync(TestDatabase db)
    {
        var sectors = await db.SectorsAsync();
        var hilton = await db.HotelAsync("Hilton");
        var room1 = await db.RoomAsync(hilton, "Conference Room 1", 13, 14, 15);
        var room2 = await db.RoomAsync(hilton, "Conference Room 2", 13, 15);

        var cib = await db.InvestorAsync(
            "CIB",
            Arrange.Window(sectors["Finance"], 13, 16),
            Arrange.Window(sectors["IT"], 13, 16),
            Arrange.Window(sectors["Restaurants"], 13, 16),
            Arrange.Window(sectors["Real Estate"], 13, 16));
        var oltob = await db.PresenterAsync("Oltob", Arrange.Window(sectors["Restaurants"], 8, 16));

        return new BriefScenario(sectors, hilton, room1, room2, cib, oltob);
    }
}
