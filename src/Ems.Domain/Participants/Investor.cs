namespace Ems.Domain.Participants;

/// <summary>An investor (a bank, fund or angel) who meets presenting companies.</summary>
public sealed class Investor : Participant, IParticipantRole<Investor>
{
    private Investor()
    {
    }

    private Investor(string name, string mobile, string? email)
        : base(name, mobile, email)
    {
    }

    public static Investor Create(string name, string mobile, string? email) => new(name, mobile, email);

    public static int CounterpartOf(int investorId, int presenterId) => presenterId;
}
