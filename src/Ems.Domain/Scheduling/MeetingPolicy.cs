namespace Ems.Domain.Scheduling;

/// <summary>Fixed business rules that apply to every meeting.</summary>
public static class MeetingPolicy
{
    /// <summary>Meetings always last exactly one hour, and so does every room slot.</summary>
    public static readonly TimeSpan Duration = TimeSpan.FromHours(1);
}
