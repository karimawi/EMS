namespace Ems.Infrastructure.Persistence;

/// <summary>Settings from the "Database" section of the configuration.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Applies any pending EF Core migrations at startup. It's on by default so a reviewer doesn't have to set anything up.</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Fills an empty database with a realistic demo event, with hotels, investors, presenters and meetings.</summary>
    public bool SeedSampleData { get; init; }
}
