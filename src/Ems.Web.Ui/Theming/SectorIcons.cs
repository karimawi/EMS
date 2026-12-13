using Ems.Domain.Sectors;
using MudBlazor;

namespace Ems.Web.Theming;

/// <summary>What each <see cref="SectorIcon"/> looks like on screen, and what the icon picker calls it.</summary>
public static class SectorIcons
{
    private static readonly Dictionary<SectorIcon, (string Svg, string Label)> Looks = new()
    {
        [SectorIcon.General] = (Icons.Material.Rounded.Category, "General"),
        [SectorIcon.Agriculture] = (Icons.Material.Rounded.Agriculture, "Agriculture"),
        [SectorIcon.ArtificialIntelligence] = (Icons.Material.Rounded.SmartToy, "AI"),
        [SectorIcon.Automotive] = (Icons.Material.Rounded.DirectionsCar, "Automotive"),
        [SectorIcon.Aviation] = (Icons.Material.Rounded.Flight, "Aviation"),
        [SectorIcon.Biotech] = (Icons.Material.Rounded.Biotech, "Biotech"),
        [SectorIcon.Cloud] = (Icons.Material.Rounded.Cloud, "Cloud"),
        [SectorIcon.Construction] = (Icons.Material.Rounded.Construction, "Construction"),
        [SectorIcon.Consulting] = (Icons.Material.Rounded.BusinessCenter, "Consulting"),
        [SectorIcon.ConsumerGoods] = (Icons.Material.Rounded.ShoppingBag, "Consumer goods"),
        [SectorIcon.Cybersecurity] = (Icons.Material.Rounded.Lock, "Cybersecurity"),
        [SectorIcon.Data] = (Icons.Material.Rounded.Analytics, "Data and analytics"),
        [SectorIcon.Design] = (Icons.Material.Rounded.Palette, "Design"),
        [SectorIcon.ECommerce] = (Icons.Material.Rounded.ShoppingCart, "E-commerce"),
        [SectorIcon.Education] = (Icons.Material.Rounded.School, "Education"),
        [SectorIcon.Electronics] = (Icons.Material.Rounded.Memory, "Electronics"),
        [SectorIcon.Energy] = (Icons.Material.Rounded.Bolt, "Energy"),
        [SectorIcon.Engineering] = (Icons.Material.Rounded.Engineering, "Engineering"),
        [SectorIcon.Entertainment] = (Icons.Material.Rounded.Movie, "Entertainment"),
        [SectorIcon.Environment] = (Icons.Material.Rounded.Forest, "Environment"),
        [SectorIcon.Fashion] = (Icons.Material.Rounded.Checkroom, "Fashion"),
        [SectorIcon.Finance] = (Icons.Material.Rounded.AccountBalance, "Finance"),
        [SectorIcon.FinTech] = (Icons.Material.Rounded.CurrencyExchange, "FinTech"),
        [SectorIcon.Healthcare] = (Icons.Material.Rounded.LocalHospital, "Healthcare"),
        [SectorIcon.Hospitality] = (Icons.Material.Rounded.Hotel, "Hospitality"),
        [SectorIcon.Insurance] = (Icons.Material.Rounded.Security, "Insurance"),
        [SectorIcon.Investment] = (Icons.Material.Rounded.CandlestickChart, "Investment"),
        [SectorIcon.Legal] = (Icons.Material.Rounded.Gavel, "Legal"),
        [SectorIcon.Logistics] = (Icons.Material.Rounded.LocalShipping, "Logistics"),
        [SectorIcon.Manufacturing] = (Icons.Material.Rounded.Factory, "Manufacturing"),
        [SectorIcon.Maritime] = (Icons.Material.Rounded.DirectionsBoat, "Maritime"),
        [SectorIcon.Marketing] = (Icons.Material.Rounded.Campaign, "Marketing"),
        [SectorIcon.Media] = (Icons.Material.Rounded.Newspaper, "Media"),
        [SectorIcon.Nonprofit] = (Icons.Material.Rounded.VolunteerActivism, "Nonprofit"),
        [SectorIcon.OilAndGas] = (Icons.Material.Rounded.OilBarrel, "Oil and gas"),
        [SectorIcon.Pharma] = (Icons.Material.Rounded.Medication, "Pharma"),
        [SectorIcon.RealEstate] = (Icons.Material.Rounded.Apartment, "Real estate"),
        [SectorIcon.Renewables] = (Icons.Material.Rounded.SolarPower, "Renewables"),
        [SectorIcon.Restaurants] = (Icons.Material.Rounded.Restaurant, "Restaurants"),
        [SectorIcon.Retail] = (Icons.Material.Rounded.Storefront, "Retail"),
        [SectorIcon.Science] = (Icons.Material.Rounded.Science, "Science"),
        [SectorIcon.Sports] = (Icons.Material.Rounded.SportsSoccer, "Sports"),
        [SectorIcon.Startups] = (Icons.Material.Rounded.RocketLaunch, "Startups"),
        [SectorIcon.Technology] = (Icons.Material.Rounded.Computer, "Technology"),
        [SectorIcon.Telecom] = (Icons.Material.Rounded.CellTower, "Telecom"),
        [SectorIcon.Tourism] = (Icons.Material.Rounded.Luggage, "Tourism"),
        [SectorIcon.Transport] = (Icons.Material.Rounded.Train, "Transport"),
    };

    /// <summary>Every icon, in the order the picker shows them.</summary>
    public static IReadOnlyList<SectorIcon> All { get; } = Enum.GetValues<SectorIcon>();

    public static string Svg(SectorIcon icon) => Looks.TryGetValue(icon, out var look) ? look.Svg : Icons.Material.Rounded.Category;

    public static string Label(SectorIcon icon) => Looks.TryGetValue(icon, out var look) ? look.Label : icon.ToString();
}
