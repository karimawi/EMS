using Ems.Domain.Common;

namespace Ems.Domain.Sectors;

/// <summary>An industry or topic, like Finance, IT or Restaurants, that investors and presenters meet about.</summary>
public sealed class Sector : Entity
{
    public const int NameMaxLength = 60;

    private Sector()
    {
    }

    public Sector(string name, SectorIcon icon = SectorIcon.General)
    {
        Rename(name);
        ChangeIcon(icon);
    }

    public string Name { get; private set; } = null!;

    /// <summary>The picture shown with the sector wherever people see it or pick it.</summary>
    public SectorIcon Icon { get; private set; }

    public void Rename(string name) => Name = Text.Required(name, "Sector name", NameMaxLength);

    public void ChangeIcon(SectorIcon icon) =>
        Icon = Enum.IsDefined(icon) ? icon : throw new DomainException("That isn't one of the sector icons.");
}
