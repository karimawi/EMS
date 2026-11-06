namespace Ems.Domain.Participants;

/// <summary>A company pitching itself to investors.</summary>
public sealed class Presenter : Participant, IParticipantRole<Presenter>
{
    private Presenter()
    {
    }

    private Presenter(string name, string mobile, string? email, string? website)
        : base(name, mobile, email, website)
    {
    }

    public static Presenter Create(string name, string mobile, string? email, string? website) =>
        new(name, mobile, email, website);

    public static int CounterpartOf(int investorId, int presenterId) => investorId;
}
