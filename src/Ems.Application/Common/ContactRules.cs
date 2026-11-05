using System.Text.RegularExpressions;

namespace Ems.Application.Common;

/// <summary>Input rules for contact details, shared by every form that collects them.</summary>
public static partial class ContactRules
{
    public const string PhoneHint = "Use 7–15 digits, optionally starting with +, e.g. +20 100 123 4567.";

    /// <summary>E.164-style: an optional '+', then 7–15 digits once spaces, dashes, dots and brackets are removed.</summary>
    public static bool IsValidPhone(string? value) =>
        value is not null && PhonePattern().IsMatch(SeparatorPattern().Replace(value, string.Empty));

    [GeneratedRegex(@"^\+?[0-9]{7,15}$")]
    private static partial Regex PhonePattern();

    [GeneratedRegex(@"[\s\-\.\(\)]")]
    private static partial Regex SeparatorPattern();
}
