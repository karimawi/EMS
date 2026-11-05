namespace Ems.Domain.Scheduling;

/// <summary>The reason an investor and a presenter cannot meet at a given time.</summary>
public enum MeetingConflict
{
    /// <summary>No investor availability window for the sector covers the whole hour.</summary>
    InvestorUnavailable,

    /// <summary>No presenter availability window for the sector covers the whole hour.</summary>
    PresenterUnavailable,

    /// <summary>The investor already has a meeting that overlaps the hour.</summary>
    InvestorBusy,

    /// <summary>The presenter already has a meeting that overlaps the hour.</summary>
    PresenterBusy,

    /// <summary>The two already have a confirmed meeting; a company pitches to an investor once.</summary>
    AlreadyMeeting,
}
