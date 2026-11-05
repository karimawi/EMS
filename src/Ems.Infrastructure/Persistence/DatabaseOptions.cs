namespace Ems.Infrastructure.Persistence;

/// <summary>Bound from the "Database" configuration section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Applies pending EF Core migrations at startup (on by default for a zero-setup review).</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Fills an empty database with a realistic demo event: hotels, investors, presenters and meetings.</summary>
    public bool SeedSampleData { get; init; }
}
