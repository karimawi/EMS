using Ems.Domain.Organizations;

namespace Ems.Application.Common;

/// <summary>Rules for contact details, shared by every form that asks for them. Phone numbers have <see cref="PhoneRules"/>.</summary>
public static class ContactRules
{
    public const string WebsiteHint = "Enter the company's public website, like efgholding.com.";

    /// <summary>A public web address. A bare domain is fine, and we add https:// ourselves.</summary>
    public static bool IsValidWebsite(string? value) => WebAddress.TryParse(value, out _);
}
