namespace Ems.Domain.Sectors;

/// <summary>
/// The picture that goes with a sector. Each one says what it stands for, and the web app decides how to draw it.
/// </summary>
/// <remarks>
/// The database stores these by name, so adding more later is fine. Renaming one would need its rows updating too.
/// </remarks>
public enum SectorIcon
{
    General,
    Agriculture,
    ArtificialIntelligence,
    Automotive,
    Aviation,
    Biotech,
    Cloud,
    Construction,
    Consulting,
    ConsumerGoods,
    Cybersecurity,
    Data,
    Design,
    ECommerce,
    Education,
    Electronics,
    Energy,
    Engineering,
    Entertainment,
    Environment,
    Fashion,
    Finance,
    FinTech,
    Healthcare,
    Hospitality,
    Insurance,
    Investment,
    Legal,
    Logistics,
    Manufacturing,
    Maritime,
    Marketing,
    Media,
    Nonprofit,
    OilAndGas,
    Pharma,
    RealEstate,
    Renewables,
    Restaurants,
    Retail,
    Science,
    Sports,
    Startups,
    Technology,
    Telecom,
    Tourism,
    Transport,
}
