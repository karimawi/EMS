namespace Ems.Infrastructure.Persistence.Seeding;

/// <summary>The sectors every new database starts with. Users can add more from the Sectors page.</summary>
internal static class SectorCatalog
{
    public static readonly IReadOnlyList<string> Defaults =
    [
        "Agriculture",
        "Education",
        "Energy",
        "Finance",
        "FinTech",
        "Healthcare",
        "IT",
        "Logistics",
        "Manufacturing",
        "Real Estate",
        "Restaurants",
        "Retail",
        "Telecom",
        "Tourism",
    ];
}
