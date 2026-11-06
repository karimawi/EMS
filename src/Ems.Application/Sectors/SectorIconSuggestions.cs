using Ems.Domain.Sectors;

namespace Ems.Application.Sectors;

/// <summary>Guesses a fitting icon from a sector's name, so a new sector looks right before anyone picks one.</summary>
public static class SectorIconSuggestions
{
    // Words people use in sector names. One of four letters or more also matches the start of a longer word ("bank"
    // finds "Banking"), while a shorter one has to be the whole word ("IT", but not "Italy"). The first match wins,
    // so specific sectors come before broad ones: "Hospitality" has to be caught before Healthcare's "hospital".
    private static readonly (SectorIcon Icon, string[] Words)[] Hints =
    [
        (SectorIcon.FinTech, ["fintech", "payment", "crypto", "blockchain"]),
        (SectorIcon.Insurance, ["insur", "takaful"]),
        (SectorIcon.Investment, ["invest", "capital", "asset", "equity", "fund", "brokerage", "securities"]),
        (SectorIcon.Finance, ["bank", "financ", "microfinance", "credit", "lending", "leasing", "factoring"]),
        (SectorIcon.ArtificialIntelligence, ["ai", "artificial"]),
        (SectorIcon.Cybersecurity, ["cyber", "security"]),
        (SectorIcon.Cloud, ["cloud", "saas"]),
        (SectorIcon.Data, ["data", "analytic"]),
        (SectorIcon.Electronics, ["electronic", "semiconductor", "hardware"]),
        (SectorIcon.Telecom, ["telecom", "communication", "wireless"]),
        (SectorIcon.Biotech, ["biotech", "genomic"]),
        (SectorIcon.Pharma, ["pharma", "drug"]),
        (SectorIcon.Hospitality, ["hotel", "hospitality", "resort"]),
        (SectorIcon.Healthcare, ["health", "medic", "hospital", "clinic"]),
        (SectorIcon.Science, ["science", "research", "chemical"]),
        (SectorIcon.Education, ["educat", "edtech", "school", "university"]),
        (SectorIcon.OilAndGas, ["oil", "gas", "petro"]),
        (SectorIcon.Renewables, ["renewable", "solar", "wind", "cleantech"]),
        (SectorIcon.Energy, ["energy", "power", "electricity", "utilit"]),
        (SectorIcon.Environment, ["environment", "sustainab", "climate", "recycl", "waste", "water"]),
        (SectorIcon.Agriculture, ["agri", "farm", "fertilizer"]),
        (SectorIcon.Restaurants, ["restaurant", "food", "beverage", "dining", "cafe", "catering"]),
        (SectorIcon.Tourism, ["touris", "travel", "leisure"]),
        (SectorIcon.Aviation, ["aviation", "airline", "airport", "aero", "air"]),
        (SectorIcon.Maritime, ["maritime", "shipping", "marine"]),
        (SectorIcon.Logistics, ["logistic", "supply", "freight", "courier", "delivery", "warehous"]),
        (SectorIcon.Automotive, ["automo", "car", "cars", "vehicle"]),
        (SectorIcon.Transport, ["transport", "rail", "mobility", "transit"]),
        (SectorIcon.Construction, ["construct", "contracting", "building", "infrastructure", "cement"]),
        (SectorIcon.RealEstate, ["estate", "propert", "proptech", "housing", "realty"]),
        (SectorIcon.Manufacturing, ["manufactur", "industr", "factory", "factories", "steel", "automation"]),
        (SectorIcon.ECommerce, ["commerce", "ecommerce", "marketplace"]),
        (SectorIcon.Retail, ["retail", "store", "shop", "supermarket", "grocer"]),
        (SectorIcon.ConsumerGoods, ["consumer", "fmcg", "goods"]),
        (SectorIcon.Fashion, ["fashion", "apparel", "textile", "clothing", "luxury"]),
        (SectorIcon.Media, ["media", "news", "publish", "broadcast"]),
        (SectorIcon.Marketing, ["marketing", "advertis", "brand"]),
        (SectorIcon.Entertainment, ["entertain", "film", "cinema", "music", "game", "gaming"]),
        (SectorIcon.Sports, ["sport", "fitness"]),
        (SectorIcon.Design, ["design", "creative", "art", "arts", "architect"]),
        (SectorIcon.Legal, ["legal", "law", "compliance"]),
        (SectorIcon.Consulting, ["consult", "advisory", "professional"]),
        (SectorIcon.Engineering, ["engineer"]),
        (SectorIcon.Startups, ["startup", "venture", "entrepreneur"]),
        (SectorIcon.Nonprofit, ["nonprofit", "charit", "ngo", "ngos", "philanthrop"]),
        (SectorIcon.Technology, ["tech", "it", "software", "digital", "comput", "internet"]),
    ];

    /// <summary>The icon that suits the name best, or <see cref="SectorIcon.General"/> when nothing does.</summary>
    public static SectorIcon Suggest(string? name)
    {
        var words = new string([.. (name ?? string.Empty).Select(c => char.IsLetterOrDigit(c) ? c : ' ')])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var (icon, hints) in Hints)
        {
            if (hints.Any(hint => words.Any(word => Matches(word, hint))))
            {
                return icon;
            }
        }

        return SectorIcon.General;
    }

    private static bool Matches(string word, string hint) => hint.Length >= 4
        ? word.StartsWith(hint, StringComparison.OrdinalIgnoreCase)
        : word.Equals(hint, StringComparison.OrdinalIgnoreCase);
}
