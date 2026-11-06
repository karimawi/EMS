using System.Text;
using Ems.Application.Invites;

namespace Ems.Web.Endpoints;

/// <summary>
/// Calendar files for a meeting or someone's whole agenda. They're ordinary links rather than downloads started from
/// the page, so a phone hands them straight to its calendar app.
/// </summary>
internal static class InviteEndpoints
{
    public static IEndpointRouteBuilder MapCalendarInvites(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/meetings/{id:int}/invite.ics",
            (int id, IInviteService invites, CancellationToken cancellationToken) => SendAsync(invites.MeetingAsync(id, cancellationToken)));
        endpoints.MapGet("/investors/{id:int}/agenda.ics",
            (int id, IInviteService invites, CancellationToken cancellationToken) => SendAsync(invites.InvestorAgendaAsync(id, cancellationToken)));
        endpoints.MapGet("/presenters/{id:int}/agenda.ics",
            (int id, IInviteService invites, CancellationToken cancellationToken) => SendAsync(invites.PresenterAgendaAsync(id, cancellationToken)));
        return endpoints;
    }

    private static async Task<IResult> SendAsync(Task<CalendarFile?> pending) =>
        await pending is { } file
            ? Results.File(Encoding.UTF8.GetBytes(file.Content), CalendarFile.ContentType, file.FileName)
            : Results.NotFound();
}
