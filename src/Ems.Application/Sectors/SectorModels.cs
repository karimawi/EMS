using Ems.Domain.Sectors;
using FluentValidation;

namespace Ems.Application.Sectors;

public sealed record SectorSummary(int Id, string Name);

/// <summary>A sector and how much it's used: interest on each side of the market, and the meetings booked.</summary>
public sealed record SectorUsage(int Id, string Name, int Investors, int Presenters, int Meetings)
{
    public bool InUse => Investors + Presenters + Meetings > 0;
}

public sealed class SectorInput
{
    public string Name { get; set; } = string.Empty;
}

public sealed class SectorInputValidator : AbstractValidator<SectorInput>
{
    public SectorInputValidator() =>
        RuleFor(input => input.Name).NotEmpty().MaximumLength(Sector.NameMaxLength);
}
