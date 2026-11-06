using Ems.Domain.Common;

namespace Ems.Domain.Sectors;

/// <summary>An industry or topic, like Finance, IT or Restaurants, that investors and presenters meet about.</summary>
public sealed class Sector : Entity
{
    public const int NameMaxLength = 60;

    private Sector()
    {
    }

    public Sector(string name) => Rename(name);

    public string Name { get; private set; } = null!;

    public void Rename(string name) => Name = Text.Required(name, "Sector name", NameMaxLength);
}
