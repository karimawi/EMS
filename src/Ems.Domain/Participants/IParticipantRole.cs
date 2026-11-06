namespace Ems.Domain.Participants;

/// <summary>
/// What makes each participant role different, at the type level. Generic code can then treat investors and
/// presenters the same way without checking which one it's holding.
/// </summary>
public interface IParticipantRole<TSelf>
    where TSelf : Participant, IParticipantRole<TSelf>
{
    static abstract TSelf Create(string name, string mobile, string? email, string? website);

    /// <summary>Who's on the other side of the table. For an investor that's the presenter, and the other way round.</summary>
    static abstract int CounterpartOf(int investorId, int presenterId);
}
