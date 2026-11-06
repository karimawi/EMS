using System.Text.RegularExpressions;

namespace Ems.Application.Common;

/// <summary>Rules for contact details, shared by every form that asks for them.</summary>
public static partial class ContactRules
{
    public const string PhoneHint = "Use 7–15 digits, optionally starting with +, e.g. +20 100 123 4567.";

    /// <summary>Roughly E.164: an optional '+' and then 7 to 15 digits, once spaces, dashes, dots and brackets are gone.</summary>
    public static bool IsValidPhone(string? value) =>
        value is not null && PhonePattern().IsMatch(SeparatorPattern().Replace(value, string.Empty));

    [GeneratedRegex(@"^\+?[0-9]{7,15}$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"[\s\-\.\(\)]")]
    private static partial Regex SeparatorPattern();
}
