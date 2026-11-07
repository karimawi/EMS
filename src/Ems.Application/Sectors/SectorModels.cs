using Ems.Domain.Sectors;
using FluentValidation;

namespace Ems.Application.Sectors;

public sealed record SectorSummary(int Id, string Name, SectorIcon Icon);

/// <summary>A sector and how much it's used: interest on each side of the market, and the meetings booked.</summary>
public sealed record SectorUsage(int Id, string Name, SectorIcon Icon, int Investors, int Presenters, int Meetings)
{
    public bool InUse => Investors + Presenters + Meetings > 0;
}

public sealed class SectorInput
{
    public string Name { get; set; } = string.Empty;

    /// <summary>The icon somebody picked. Left empty, a new sector gets whichever one suits its name.</summary>
    public SectorIcon? Icon { get; set; }
}

public sealed class SectorInputValidator : AbstractValidator<SectorInput>
{
    public SectorInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().WithMessage("Enter the sector's name.").MaximumLength(Sector.NameMaxLength);
        RuleFor(input => input.Icon).IsInEnum();
    }
}
