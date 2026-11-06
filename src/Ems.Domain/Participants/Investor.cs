namespace Ems.Domain.Participants;

/// <summary>An investor, such as a bank, a fund or an angel, who meets the presenting companies.</summary>
public sealed class Investor : Participant, IParticipantRole<Investor>
{
    private Investor()
    {
    }

    private Investor(string name, string mobile, string? email, string? website)
        : base(name, mobile, email, website)
    {
    }

    public static Investor Create(string name, string mobile, string? email, string? website) =>
        new(name, mobile, email, website);

    public static int CounterpartOf(int investorId, int presenterId) => presenterId;
}
