namespace Ems.Domain.Participants;

/// <summary>
/// Type-level facts about a participant role, so generic code can work with investors and presenters alike
/// without branching on the type.
/// </summary>
public interface IParticipantRole<TSelf>
    where TSelf : Participant, IParticipantRole<TSelf>
{
    static abstract TSelf Create(string name, string mobile, string? email);

    /// <summary>The other side of a meeting: an investor's counterpart is the presenter, and vice versa.</summary>
    static abstract int CounterpartOf(int investorId, int presenterId);
}
