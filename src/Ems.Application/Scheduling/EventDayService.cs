using Ems.Application.Abstractions;
using Ems.Application.Invites;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Scheduling;

/// <summary>The days the event runs on.</summary>
public interface IEventDayService
{
    /// <summary>
    /// Every day a room slot is on, earliest first. The slots are what make a day part of the event, because meetings
    /// can only happen in them. Before any slot exists it's just the configured first day.
    /// </summary>
    Task<IReadOnlyList<DateOnly>> ListAsync(CancellationToken cancellationToken = default);
}

internal sealed class EventDayService(IEmsDbContextFactory dbFactory, EventCalendar calendar) : IEventDayService
{
    public async Task<IReadOnlyList<DateOnly>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var days = await db.RoomSlots.Select(slot => slot.Date).Distinct().OrderBy(day => day).ToListAsync(cancellationToken);
        return days.Count > 0 ? days : [calendar.FirstDay];
    }
}
