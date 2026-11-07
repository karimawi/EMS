using Ems.Application.Invites;
using Ems.Application.Reservations;
using Ems.Application.Sectors;
using Ems.Domain.Participants;

namespace Ems.Application.Participants;

/// <summary>Puts together the printable schedule for one investor or presenter.</summary>
public interface IScheduleSheetService
{
    /// <summary>The investor's day, or <see langword="null"/> if there's no such investor.</summary>
    Task<ScheduleSheet?> InvestorAsync(int investorId, CancellationToken cancellationToken = default);

    /// <summary>The presenter's day, or <see langword="null"/> if there's no such presenter.</summary>
    Task<ScheduleSheet?> PresenterAsync(int presenterId, CancellationToken cancellationToken = default);
}

internal sealed class ScheduleSheetService(
    IParticipantService<Investor> investors,
    IParticipantService<Presenter> presenters,
    IReservationService reservations,
    ISectorService sectors,
    EventCalendar calendar) : IScheduleSheetService
{
    public Task<ScheduleSheet?> InvestorAsync(int investorId, CancellationToken cancellationToken = default) =>
        LoadAsync(investors, presenters, investorId, new MeetingQuery { InvestorId = investorId }, isInvestor: true, cancellationToken);

    public Task<ScheduleSheet?> PresenterAsync(int presenterId, CancellationToken cancellationToken = default) =>
        LoadAsync(presenters, investors, presenterId, new MeetingQuery { PresenterId = presenterId }, isInvestor: false, cancellationToken);

    private async Task<ScheduleSheet?> LoadAsync<TPerson, TCounterpart>(
        IParticipantService<TPerson> people,
        IParticipantService<TCounterpart> counterparts,
        int personId,
        MeetingQuery query,
        bool isInvestor,
        CancellationToken cancellationToken)
        where TPerson : Participant
        where TCounterpart : Participant
    {
        if ((await people.ListAsync(cancellationToken)).FirstOrDefault(person => person.Id == personId) is not { } person)
        {
            return null;
        }

        var meetings = await reservations.ListAsync(query, cancellationToken);
        var counterpartIcons = (await counterparts.ListAsync(cancellationToken)).ToDictionary(counterpart => counterpart.Id, counterpart => counterpart.IconId);
        var sectorIcons = (await sectors.ListAsync(cancellationToken)).ToDictionary(sector => sector.Id, sector => sector.Icon);
        return ScheduleSheet.Build(person, isInvestor, calendar.Day, meetings, counterpartIcons, sectorIcons);
    }
}
