namespace Ems.Domain.Common;

/// <summary>Tidies free text before it gets into the model, so "  Hilton   Cairo " and "Hilton Cairo" end up as the same value.</summary>
internal static class Text
{
    private static readonly char[] PhoneSeparators = [' ', '-', '.', '(', ')'];

    /// <summary>Collapses whitespace, then checks the value is there and fits in <paramref name="maxLength"/>.</summary>
    public static string Required(string? value, string field, int maxLength) =>
        Optional(value, field, maxLength) ?? throw new DomainException($"{field} is required.");

    /// <summary>Collapses whitespace. Blank input comes back as <see langword="null"/>.</summary>
    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var collapsed = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= maxLength
            ? collapsed
            : throw new DomainException($"{field} cannot be longer than {maxLength} characters.");
    }

    /// <summary>Drops the usual separators from a phone number and keeps the digits plus any leading '+'.</summary>
    public static string? Phone(string? value, string field, int maxLength)
    {
        var compact = string.Concat((value ?? string.Empty).Split(PhoneSeparators, StringSplitOptions.RemoveEmptyEntries));
        return Optional(compact, field, maxLength);
    }
}
