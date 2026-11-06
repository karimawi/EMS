using System.Globalization;
using Ems.Application.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Application.Invites;

/// <summary>A calendar file to download, named after what's in it.</summary>
public sealed record CalendarFile(string FileName, string Content)
{
    public const string ContentType = "text/calendar; charset=utf-8";
}

/// <summary>Calendar invites and WhatsApp confirmations for meetings. Neither needs an account or an API key.</summary>
public interface IInviteService
{
    /// <summary>An invite for one confirmed meeting, or <see langword="null"/> if there's no such meeting.</summary>
    Task<CalendarFile?> MeetingAsync(int reservationId, CancellationToken cancellationToken = default);

    /// <summary>All of an investor's confirmed meetings in one file, or <see langword="null"/> if they have none.</summary>
    Task<CalendarFile?> InvestorAgendaAsync(int investorId, CancellationToken cancellationToken = default);

    /// <summary>All of a presenter's confirmed meetings in one file, or <see langword="null"/> if they have none.</summary>
    Task<CalendarFile?> PresenterAgendaAsync(int presenterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// A WhatsApp chat with the investor or the presenter, with the confirmation already typed in. It's
    /// <see langword="null"/> when the mobile number can't be turned into an international one.
    /// </summary>
    Uri? WhatsAppLink(MeetingSummary meeting, bool toInvestor);
}

internal sealed class InviteService(IReservationService reservations, EventCalendar calendar, TimeProvider clock) : IInviteService
{
    private static readonly char[] UnsafeFileNameCharacters = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    public async Task<CalendarFile?> MeetingAsync(int reservationId, CancellationToken cancellationToken = default)
    {
        var meeting = (await reservations.ListAsync(new MeetingQuery { ReservationId = reservationId }, cancellationToken)).SingleOrDefault();
        return meeting is null ? null : File($"{meeting.InvestorName} meets {meeting.PresenterName}", [meeting]);
    }

    public async Task<CalendarFile?> InvestorAgendaAsync(int investorId, CancellationToken cancellationToken = default)
    {
        var meetings = await reservations.ListAsync(new MeetingQuery { InvestorId = investorId }, cancellationToken);
        return meetings.Count == 0 ? null : File($"{meetings[0].InvestorName} agenda", meetings);
    }

    public async Task<CalendarFile?> PresenterAgendaAsync(int presenterId, CancellationToken cancellationToken = default)
    {
        var meetings = await reservations.ListAsync(new MeetingQuery { PresenterId = presenterId }, cancellationToken);
        return meetings.Count == 0 ? null : File($"{meetings[0].PresenterName} agenda", meetings);
    }

    public Uri? WhatsAppLink(MeetingSummary meeting, bool toInvestor)
    {
        ArgumentNullException.ThrowIfNull(meeting);

        var (name, mobile, counterpart) = toInvestor
            ? (meeting.InvestorName, meeting.InvestorMobile, meeting.PresenterName)
            : (meeting.PresenterName, meeting.PresenterMobile, meeting.InvestorName);
        if (InternationalNumber(mobile) is not { } number)
        {
            return null;
        }

        var day = calendar.Day.ToString("dddd d MMMM", CultureInfo.InvariantCulture);
        var message = $"Hello {name}, this confirms your {meeting.SectorName} meeting with {counterpart} on {day}, "
            + $"from {meeting.Time.Start.ToDisplayString()} to {meeting.Time.End.ToDisplayString()}, in {meeting.RoomName} at {meeting.HotelName}. See you there!";
        return new Uri($"https://wa.me/{number}?text={Uri.EscapeDataString(message)}");
    }

    // wa.me wants the full international number, digits only. A local number with one leading 0 gets the event's
    // country code, and 00 is the same as +.
    private string? InternationalNumber(string mobile)
    {
        var digits = string.Concat(mobile.Where(char.IsAsciiDigit));
        return digits switch
        {
            { Length: 0 } => null,
            _ when mobile.TrimStart().StartsWith('+') => digits,
            _ when digits.StartsWith("00", StringComparison.Ordinal) => digits[2..],
            _ when digits.StartsWith('0') => calendar.Options.CountryCode + digits[1..],
            _ => digits,
        };
    }

    private CalendarFile File(string title, IEnumerable<MeetingSummary> meetings) => new(
        string.Concat(title.Where(character => !char.IsControl(character) && !UnsafeFileNameCharacters.Contains(character))) + ".ics",
        CalendarWriter.Write(meetings, calendar, clock.GetUtcNow().UtcDateTime));
}
