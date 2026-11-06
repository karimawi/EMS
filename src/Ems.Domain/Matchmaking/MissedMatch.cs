using Ems.Domain.Scheduling;

namespace Ems.Domain.Matchmaking;

/// <summary>Why a presenter who offers the sector can't meet the investor at any hour that could be booked.</summary>
public enum MissReason
{
    /// <summary>They already have a meeting together, and a company only pitches to the same investor once.</summary>
    AlreadyMeeting,

    /// <summary>Their hours for the sector never overlap for as long as a meeting.</summary>
    NoSharedHours,

    /// <summary>They're both free at some point, but no room has an open slot then.</summary>
    NoFreeRoom,

    /// <summary>At every hour they're both free and a room is open, one of them already has a meeting.</summary>
    Busy,
}

/// <summary>An hour that didn't work out, and the rule it broke.</summary>
public sealed record HourConflict(TimeRange Time, MeetingConflict Conflict);

/// <summary>A presenter who can't meet the investor about the sector, and why.</summary>
/// <param name="PresenterId">The presenter.</param>
/// <param name="Reason">The reason, from the most basic up.</param>
/// <param name="SharedTime">When their hours for the sector overlap, whether or not a room is free then.</param>
/// <param name="Conflicts">
/// For <see cref="MissReason.Busy"/>, each hour with an open room and who's booked then. For
/// <see cref="MissReason.AlreadyMeeting"/>, the meeting they already have.
/// </param>
public sealed record MissedMatch(int PresenterId, MissReason Reason, IReadOnlyList<TimeRange> SharedTime, IReadOnlyList<HourConflict> Conflicts);
