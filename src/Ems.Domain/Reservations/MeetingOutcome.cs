namespace Ems.Domain.Reservations;

/// <summary>
/// How a meeting went, as the organizers record it on the day: booked, then checked in, then one of three results.
/// </summary>
public enum MeetingOutcome
{
    /// <summary>Booked, and nobody has checked in yet.</summary>
    Scheduled,

    /// <summary>Both sides are here and the meeting is under way.</summary>
    CheckedIn,

    /// <summary>The investor wants to talk about a deal.</summary>
    DealInterest,

    /// <summary>The investor asked for a follow-up: more material, or a second meeting.</summary>
    FollowUp,

    /// <summary>They met, and it isn't a fit.</summary>
    NoMatch,
}

public static class MeetingOutcomes
{
    /// <summary>The meeting has taken place, or is taking place now.</summary>
    public static bool IsHeld(this MeetingOutcome outcome) => outcome != MeetingOutcome.Scheduled;

    /// <summary>There's a result: a deal, a follow-up or no match.</summary>
    public static bool HasResult(this MeetingOutcome outcome) =>
        outcome is MeetingOutcome.DealInterest or MeetingOutcome.FollowUp or MeetingOutcome.NoMatch;

    /// <summary>The investor wants more: a deal or a follow-up.</summary>
    public static bool IsInterest(this MeetingOutcome outcome) => outcome is MeetingOutcome.DealInterest or MeetingOutcome.FollowUp;
}
