using Ems.Application.Common;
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
    /// <see langword="null"/> when the number is a landline, or can't be turned into an international one.
    /// </summary>
    Uri? WhatsAppLink(MeetingSummary meeting, bool toInvestor);

    /// <summary>
    /// An email to the investor or the presenter, with a formal confirmation already written, ready to send from the
    /// organizer's own mail app. It's <see langword="null"/> when there's no email address on file.
    /// </summary>
    /// <param name="meeting">The meeting to confirm.</param>
    /// <param name="toInvestor">Whether it goes to the investor rather than the presenter.</param>
    /// <param name="calendarLink">Where the meeting's calendar invite can be downloaded, to mention in the email.</param>
    Uri? EmailLink(MeetingSummary meeting, bool toInvestor, Uri? calendarLink = null);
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
        // WhatsApp lives on mobiles: a landline has nobody to read the message.
        if (calendar.PhoneKindOf(mobile) == PhoneKind.Landline || InternationalNumber(mobile) is not { } number)
        {
            return null;
        }

        var message = $"Hello {name}, this confirms your {meeting.SectorName} meeting with {counterpart} on {meeting.Time.Day.ToLongDisplayString()}, "
            + $"from {meeting.Time.Start.ToDisplayString()} to {meeting.Time.End.ToDisplayString()}, in {meeting.RoomName} at {meeting.HotelName}. See you there!";
        return new Uri($"https://wa.me/{number}?text={Uri.EscapeDataString(message)}");
    }

    public Uri? EmailLink(MeetingSummary meeting, bool toInvestor, Uri? calendarLink = null)
    {
        ArgumentNullException.ThrowIfNull(meeting);

        var (name, email, counterpart) = toInvestor
            ? (meeting.InvestorName, meeting.InvestorEmail, meeting.PresenterName)
            : (meeting.PresenterName, meeting.PresenterEmail, meeting.InvestorName);
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var day = meeting.Time.Day.ToString("dddd d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        var subject = $"Meeting confirmation: {meeting.InvestorName} and {meeting.PresenterName}, {meeting.Time.Day.ToLongDisplayString()} at {meeting.Time.Start.ToDisplayString()}";
        var body = string.Join("\r\n",
        [
            $"Dear {name},",
            string.Empty,
            $"We are pleased to confirm your {meeting.SectorName} meeting with {counterpart} at {calendar.Options.Name}.",
            string.Empty,
            $"Date: {day}",
            $"Time: {meeting.Time.Start.ToDisplayString()} to {meeting.Time.End.ToDisplayString()} ({TimeZoneName})",
            $"Venue: {meeting.RoomName}, {meeting.HotelName}",
            $"Sector: {meeting.SectorName}",
            .. calendarLink is null ? Array.Empty<string>() : [string.Empty, $"To add the meeting to your calendar, open {calendarLink.AbsoluteUri}"],
            string.Empty,
            "Should anything change, we will let you know right away. We look forward to welcoming you.",
            string.Empty,
            "Kind regards,",
            "The EFG Holding Events team",
        ]);
        // The address keeps its @, which some mail apps won't read as %40.
        var address = Uri.EscapeDataString(email.Trim()).Replace("%40", "@", StringComparison.Ordinal);
        return new Uri($"mailto:{address}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(body)}");
    }

    // "Cairo time", from the configured zone, or the zone's own name when it isn't a city.
    private string TimeZoneName => calendar.Options.TimeZone.Split('/') is [_, var city] ? $"{city.Replace('_', ' ')} time" : calendar.Zone.StandardName;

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
