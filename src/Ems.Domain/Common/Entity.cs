namespace Ems.Domain.Common;

/// <summary>Base class for anything we store under a database-generated id.</summary>
public abstract class Entity
{
    public int Id { get; private set; }
}
