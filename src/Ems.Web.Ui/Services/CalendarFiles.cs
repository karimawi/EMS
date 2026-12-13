using System.Text;
using Ems.Application.Invites;

namespace Ems.Web.Services;

/// <summary>
/// Calendar files for a meeting or someone's whole agenda. The server app serves them as ordinary links, which a phone
/// hands straight to its calendar app. The browser demo has no server to serve them, so there the page builds the file
/// and saves it.
/// </summary>
public sealed class CalendarFiles(IInviteService invites, BrowserFiles files, HostInfo host)
{
    /// <summary>The link to a meeting's calendar file, or <see langword="null"/> where the page has to save it itself.</summary>
    public string? MeetingLink(int reservationId) => host.IsBrowserDemo ? null : $"meetings/{reservationId}/invite.ics";

    /// <summary>The link to an investor's or presenter's agenda, or <see langword="null"/> where the page saves it itself.</summary>
    public string? AgendaLink(bool investor, int participantId) =>
        host.IsBrowserDemo ? null : $"{(investor ? "investors" : "presenters")}/{participantId}/agenda.ics";

    /// <summary>Saves a meeting's calendar file, where there's no link to follow.</summary>
    public async Task SaveMeetingAsync(int reservationId)
    {
        if (MeetingLink(reservationId) is null && await invites.MeetingAsync(reservationId) is { } file)
        {
            await SaveAsync(file);
        }
    }

    /// <summary>Saves someone's agenda, where there's no link to follow.</summary>
    public async Task SaveAgendaAsync(bool investor, int participantId)
    {
        if (AgendaLink(investor, participantId) is not null)
        {
            return;
        }

        var file = investor ? await invites.InvestorAgendaAsync(participantId) : await invites.PresenterAgendaAsync(participantId);
        if (file is not null)
        {
            await SaveAsync(file);
        }
    }

    private Task SaveAsync(CalendarFile file) => files.DownloadAsync(file.FileName, Encoding.UTF8.GetBytes(file.Content));
}
