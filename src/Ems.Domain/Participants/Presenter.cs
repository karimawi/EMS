namespace Ems.Domain.Participants;

/// <summary>A company that presents itself to investors in search of investment.</summary>
public sealed class Presenter : Participant, IParticipantRole<Presenter>
{
    private Presenter()
    {
    }

    private Presenter(string name, string mobile, string? email)
        : base(name, mobile, email)
    {
    }

    public static Presenter Create(string name, string mobile, string? email) => new(name, mobile, email);

    public static int CounterpartOf(int investorId, int presenterId) => investorId;
}
