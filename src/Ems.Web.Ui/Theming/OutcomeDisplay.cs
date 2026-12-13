using Ems.Domain.Reservations;
using MudBlazor;

namespace Ems.Web.Theming;

/// <summary>How each meeting outcome reads on screen: its words, its icon and its style.</summary>
public static class OutcomeDisplay
{
    public static IReadOnlyList<MeetingOutcome> All { get; } = Enum.GetValues<MeetingOutcome>();

    public static string Label(MeetingOutcome outcome) => outcome switch
    {
        MeetingOutcome.CheckedIn => "Checked in",
        MeetingOutcome.DealInterest => "Deal interest",
        MeetingOutcome.FollowUp => "Follow-up requested",
        MeetingOutcome.NoMatch => "No match",
        _ => "Scheduled",
    };

    public static string Icon(MeetingOutcome outcome) => outcome switch
    {
        MeetingOutcome.CheckedIn => Icons.Material.Rounded.HowToReg,
        MeetingOutcome.DealInterest => Icons.Material.Rounded.Paid,
        MeetingOutcome.FollowUp => Icons.Material.Rounded.EventRepeat,
        MeetingOutcome.NoMatch => Icons.Material.Rounded.DoNotDisturbOn,
        _ => Icons.Material.Rounded.Schedule,
    };

    public static string CssClass(MeetingOutcome outcome) => outcome switch
    {
        MeetingOutcome.CheckedIn => "is-checked-in",
        MeetingOutcome.DealInterest => "is-deal",
        MeetingOutcome.FollowUp => "is-follow-up",
        MeetingOutcome.NoMatch => "is-no-match",
        _ => "is-scheduled",
    };
}
