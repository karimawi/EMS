namespace Ems.Domain.Common;

/// <summary>Normalizes free text before it enters the model, so "  Hilton   Cairo " and "Hilton Cairo" are the same value.</summary>
internal static class Text
{
    private static readonly char[] PhoneSeparators = [' ', '-', '.', '(', ')'];

    /// <summary>Collapses whitespace and enforces presence and <paramref name="maxLength"/>.</summary>
    public static string Required(string? value, string field, int maxLength) =>
        Optional(value, field, maxLength) ?? throw new DomainException($"{field} is required.");

    /// <summary>Collapses whitespace; a blank value becomes <see langword="null"/>.</summary>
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

    /// <summary>Strips formatting characters from a phone number, keeping digits and a leading '+'.</summary>
    public static string? Phone(string? value, string field, int maxLength)
    {
        var compact = string.Concat((value ?? string.Empty).Split(PhoneSeparators, StringSplitOptions.RemoveEmptyEntries));
        return Optional(compact, field, maxLength);
    }
}
