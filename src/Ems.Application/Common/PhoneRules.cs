using System.Globalization;
using PhoneNumbers;

namespace Ems.Application.Common;

/// <summary>A country a phone number can belong to: its region code, its dialling code and its name.</summary>
public sealed record PhoneCountry(string Region, int DialCode, string Name);

/// <summary>What a number rings, as far as its country's numbering plan says.</summary>
public enum PhoneKind
{
    /// <summary>Not a valid number, or one the plan doesn't pin down, like a US number (mobiles and landlines share ranges).</summary>
    Unknown,

    Mobile,

    Landline,
}

/// <summary>What checking a phone number found: the number in E.164 form if it's valid, otherwise why not.</summary>
public sealed record PhoneCheck(string? Number, string? Problem)
{
    public bool IsValid => Number is not null;
}

/// <summary>
/// Phone numbers checked country by country with Google's libphonenumber data, the same rules Android and Gmail use.
/// A number is stored in E.164 form (+201001234567) and shown in the international format (+20 100 123 4567).
/// </summary>
public static class PhoneRules
{
    /// <summary>The country numbers belong to when they're written without a +, if nothing else is configured.</summary>
    public const string DefaultRegion = "EG";

    private static readonly PhoneNumberUtil Util = PhoneNumberUtil.GetInstance();

    /// <summary>Every country libphonenumber knows, by English name.</summary>
    public static IReadOnlyList<PhoneCountry> Countries { get; } =
    [
        .. Util.GetSupportedRegions()
            .Select(region => new PhoneCountry(region, Util.GetCountryCodeForRegion(region), CountryName(region)))
            .OrderBy(country => country.Name, StringComparer.Create(CultureInfo.InvariantCulture, ignoreCase: true)),
    ];

    /// <summary>The country of a dialling code like "20", or <see cref="DefaultRegion"/> for one we don't know.</summary>
    public static string RegionForDialCode(string? dialCode) =>
        int.TryParse(dialCode, NumberStyles.None, CultureInfo.InvariantCulture, out var code)
        && Util.GetRegionCodeForCountryCode(code) is { } region && region != "ZZ"
            ? region
            : DefaultRegion;

    public static PhoneCountry? Country(string? region) => Countries.FirstOrDefault(country => country.Region == region);

    /// <summary>
    /// Checks <paramref name="value"/> as a number in <paramref name="region"/>, unless it starts with + and says where
    /// it's from. Mobiles and landlines are both fine; <paramref name="mobile"/> only picks the example a mistake shows.
    /// </summary>
    public static PhoneCheck Check(string? value, string region, bool mobile)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new PhoneCheck(null, mobile ? "Enter a mobile number." : "Enter a phone number.");
        }

        if (!TryParse(value, region, out var number))
        {
            return new PhoneCheck(null, $"That isn't a phone number. Write it like {Example(region, mobile)}.");
        }

        var country = Country(Util.GetRegionCodeForCountryCode(number.CountryCode));
        var countryRegion = country?.Region ?? region;
        if (!Util.IsValidNumber(number))
        {
            var where = country is null ? $"for +{number.CountryCode}" : $"in {country.Name}";
            return new PhoneCheck(null, $"That isn't a valid number {where}. Write it like {Example(countryRegion, mobile)}.");
        }

        return new PhoneCheck(Util.Format(number, PhoneNumberFormat.E164), null);
    }

    /// <summary>The number in E.164 form if it parses, even when it isn't valid; otherwise what was typed, trimmed.</summary>
    public static string? Normalize(string? value, string region) =>
        string.IsNullOrWhiteSpace(value) ? null
        : TryParse(value, region, out var number) ? Util.Format(number, PhoneNumberFormat.E164)
        : value.Trim();

    /// <summary>The country a number written with a + belongs to, if it can tell.</summary>
    public static string? RegionOf(string? value) =>
        value is not null && TryParse(value, "ZZ", out var number) && Util.GetRegionCodeForNumber(number) is { } region && region != "ZZ"
            ? region
            : null;

    /// <summary>
    /// A stored number the way people read it, like +20 100 123 4567. One written without a + (an older entry, or one
    /// from an import) is read as a number in <paramref name="region"/>. Anything unreadable comes back as it is.
    /// </summary>
    public static string Display(string? value, string region = DefaultRegion) =>
        value is not null && TryParse(value, region, out var number) && Util.IsValidNumber(number)
            ? Util.Format(number, PhoneNumberFormat.INTERNATIONAL)
            : value ?? string.Empty;

    /// <summary>Whether a stored number is a mobile or a landline. A number without a + is read as one in <paramref name="region"/>.</summary>
    public static PhoneKind KindOf(string? value, string region = DefaultRegion) =>
        value is not null && TryParse(value, region, out var number) && Util.IsValidNumber(number)
            ? Util.GetNumberType(number) switch
            {
                PhoneNumberType.MOBILE => PhoneKind.Mobile,
                PhoneNumberType.FIXED_LINE => PhoneKind.Landline,
                _ => PhoneKind.Unknown,
            }
            : PhoneKind.Unknown;

    /// <summary>
    /// Whether a search matches a number however either is written: "0100 555", "100555" and "+20 100 555" all find
    /// +201005550101. Searches with fewer than three digits match nothing, so a name search doesn't hit every number.
    /// </summary>
    public static bool Matches(string? value, string? search, string region = DefaultRegion)
    {
        var wanted = Digits(search);
        if (value is null || wanted.Length < 3)
        {
            return false;
        }

        return Digits(value).Contains(wanted, StringComparison.Ordinal)
            || (TryParse(value, region, out var number)
                && (Digits(Util.Format(number, PhoneNumberFormat.E164)).Contains(wanted, StringComparison.Ordinal)
                    || Digits(Util.Format(number, PhoneNumberFormat.NATIONAL)).Contains(wanted, StringComparison.Ordinal)));
    }

    /// <summary>The number as it's written inside its own country, like 0100 123 4567, for a form to show.</summary>
    public static string National(string value, string region) =>
        TryParse(value, region, out var number) ? Util.Format(number, PhoneNumberFormat.NATIONAL) : value;

    /// <summary>An example number from the country, written the way people there write it.</summary>
    public static string Example(string region, bool mobile) =>
        Util.GetExampleNumberForType(region, mobile ? PhoneNumberType.MOBILE : PhoneNumberType.FIXED_LINE) is { } example
            ? Util.Format(example, PhoneNumberFormat.NATIONAL)
            : "+20 100 123 4567";

    private static string Digits(string? value) => string.Concat((value ?? string.Empty).Where(char.IsAsciiDigit));

    private static bool TryParse(string value, string region, out PhoneNumber number)
    {
        try
        {
            number = Util.Parse(value, region);
            return true;
        }
        catch (NumberParseException)
        {
            number = null!;
            return false;
        }
    }

    // English names from .NET; a few territories it has no name for keep their code.
    private static string CountryName(string region)
    {
        try
        {
            return new RegionInfo(region).EnglishName;
        }
        catch (ArgumentException)
        {
            return region;
        }
    }
}
