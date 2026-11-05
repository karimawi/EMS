namespace Ems.Domain.Common;

/// <summary>Base type for persisted domain objects identified by a database-generated key.</summary>
public abstract class Entity
{
    public int Id { get; private set; }
}
