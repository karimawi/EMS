using Ems.Domain.Sectors;

namespace Ems.Infrastructure.Persistence.Seeding;

/// <summary>The sectors every new database starts with. People can add more on the Sectors page.</summary>
internal static class SectorCatalog
{
    public static readonly IReadOnlyList<(string Name, SectorIcon Icon)> Defaults =
    [
        ("Agriculture", SectorIcon.Agriculture),
        ("Education", SectorIcon.Education),
        ("Energy", SectorIcon.Energy),
        ("Finance", SectorIcon.Finance),
        ("FinTech", SectorIcon.FinTech),
        ("Healthcare", SectorIcon.Healthcare),
        ("IT", SectorIcon.Technology),
        ("Logistics", SectorIcon.Logistics),
        ("Manufacturing", SectorIcon.Manufacturing),
        ("Real Estate", SectorIcon.RealEstate),
        ("Restaurants", SectorIcon.Restaurants),
        ("Retail", SectorIcon.Retail),
        ("Telecom", SectorIcon.Telecom),
        ("Tourism", SectorIcon.Tourism),
    ];
}
