namespace Ems.Domain.Scheduling;

/// <summary>Why an investor and a presenter can't meet at a particular time.</summary>
public enum MeetingConflict
{
    /// <summary>The investor has no window for this sector that covers the whole hour.</summary>
    InvestorUnavailable,

    /// <summary>The presenter has no window for this sector that covers the whole hour.</summary>
    PresenterUnavailable,

    /// <summary>The investor already has a meeting during that hour.</summary>
    InvestorBusy,

    /// <summary>The presenter already has a meeting during that hour.</summary>
    PresenterBusy,

    /// <summary>They already have a meeting booked together. A company only pitches to the same investor once.</summary>
    AlreadyMeeting,
}
