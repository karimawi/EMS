namespace Ems.Domain.Scheduling;

/// <summary>Business constants that govern every meeting.</summary>
public static class MeetingPolicy
{
    /// <summary>Every investor–presenter meeting lasts exactly one hour, so every room slot does too.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromHours(1);
}
