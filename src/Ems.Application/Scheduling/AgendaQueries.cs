using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Scheduling;

/// <summary>Loads the <see cref="ParticipantAgenda"/>s every scheduling decision starts from, in one round trip per role.</summary>
internal static class AgendaQueries
{
    public static async Task<List<ParticipantAgenda>> LoadAsync<TParticipant>(
        IQueryable<TParticipant> participants, CancellationToken cancellationToken)
        where TParticipant : Participant, IParticipantRole<TParticipant>
    {
        var rows = await participants
            .AsNoTracking()
            .Select(participant => new
            {
                participant.Id,
                Windows = participant.Availability
                    .Select(window => new { window.SectorId, window.Date, window.StartTime, window.EndTime })
                    .ToList(),
                Meetings = participant.Reservations
                    .Where(reservation => reservation.Status == ReservationStatus.Confirmed)
                    .Select(reservation => new
                    {
                        reservation.InvestorId,
                        reservation.PresenterId,
                        reservation.SectorId,
                        reservation.RoomSlot.Date,
                        reservation.RoomSlot.StartTime,
                        reservation.RoomSlot.EndTime,
                    })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ParticipantAgenda(
                row.Id,
                row.Windows.Select(window => new SectorWindow(window.SectorId, new TimeRange(window.Date, window.StartTime, window.EndTime))),
                row.Meetings.Select(meeting => new BookedMeeting(
                    TParticipant.CounterpartOf(meeting.InvestorId, meeting.PresenterId),
                    meeting.SectorId,
                    new TimeRange(meeting.Date, meeting.StartTime, meeting.EndTime)))))
            .ToList();
    }
}
