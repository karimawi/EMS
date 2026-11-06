namespace Ems.Domain.Scheduling;

/// <summary>
/// The one place that decides whether an investor and a presenter can meet. Manual booking, the match finder and
/// the auto-scheduler all ask this class, so they can never disagree about the rules.
/// </summary>
public static class MeetingRules
{
    /// <summary>Returns the first rule the meeting would break, or <see langword="null"/> if they're good to meet.</summary>
    public static MeetingConflict? FindConflict(
        ParticipantAgenda investor, ParticipantAgenda presenter, int sectorId, TimeRange time)
    {
        ArgumentNullException.ThrowIfNull(investor);
        ArgumentNullException.ThrowIfNull(presenter);

        if (!investor.IsOpenTo(sectorId, time)) return MeetingConflict.InvestorUnavailable;
        if (!presenter.IsOpenTo(sectorId, time)) return MeetingConflict.PresenterUnavailable;
        if (!investor.IsFreeDuring(time)) return MeetingConflict.InvestorBusy;
        if (!presenter.IsFreeDuring(time)) return MeetingConflict.PresenterBusy;
        if (investor.IsMeeting(presenter.ParticipantId)) return MeetingConflict.AlreadyMeeting;

        return null;
    }

    public static bool CanMeet(ParticipantAgenda investor, ParticipantAgenda presenter, int sectorId, TimeRange time) =>
        FindConflict(investor, presenter, sectorId, time) is null;

    /// <summary>A sector the two could meet about at <paramref name="time"/> (the lowest id wins), if there is one.</summary>
    public static int? FindCommonSector(ParticipantAgenda investor, ParticipantAgenda presenter, TimeRange time)
    {
        ArgumentNullException.ThrowIfNull(investor);
        ArgumentNullException.ThrowIfNull(presenter);

        return investor.SectorsOpenAt(time)
            .Intersect(presenter.SectorsOpenAt(time))
            .Where(sectorId => CanMeet(investor, presenter, sectorId, time))
            .Order()
            .Select(sectorId => (int?)sectorId)
            .FirstOrDefault();
    }
}
