using MudBlazor;

namespace Ems.Web.Components.Pages.Participants;

/// <summary>How one participant role is named and explained on screen.</summary>
public sealed record ParticipantRole(string Singular, string Plural, string Description, string Icon, string Counterpart)
{
    public static readonly ParticipantRole Investor = new(
        "Investor",
        "Investors",
        "Banks, funds and angels, with the sectors they invest in and the hours they can meet about each.",
        Icons.Material.Rounded.AccountBalance,
        "Presenter");

    public static readonly ParticipantRole Presenter = new(
        "Presenter",
        "Presenters",
        "Companies pitching for investment, with the sectors they operate in and the hours they can present.",
        Icons.Material.Rounded.RocketLaunch,
        "Investor");

    public bool IsInvestor => this == Investor;
}
