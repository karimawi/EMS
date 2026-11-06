using System.Globalization;

namespace Ems.Web.Services;

/// <summary>Little text helpers so numbers read the same on every screen.</summary>
public static class Format
{
    /// <summary>Turns 0.375 into "38%".</summary>
    public static string Percent(double share) =>
        Math.Round(share * 100, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) + "%";

    /// <summary>"1 room", but "3 rooms".</summary>
    public static string Plural(int count, string noun) =>
        $"{count.ToString(CultureInfo.InvariantCulture)} {noun}{(count == 1 ? string.Empty : "s")}";
}
