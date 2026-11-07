using System.Text;
using Ems.Application.Invites;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Tests.Support;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Invites;

public sealed class InviteServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private BriefScenario _brief = null!;

    private IInviteService Invites => _db.Get<IInviteService>();

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _brief = await BriefScenario.ArrangeAsync(_db);
    }

    public ValueTask DisposeAsync() => _db.DisposeAsync();

    [Fact]
    public async Task An_invite_puts_the_meeting_on_the_event_day_in_utc()
    {
        var invite = (await Invites.MeetingAsync(await BookAt(13, "Bring the menu; samples, too")))!;
        var lines = Unfold(invite.Content);

        // 1 PM in Cairo in November is 11:00 UTC.
        Assert.Equal("CIB meets Oltob.ics", invite.FileName);
        Assert.Contains("DTSTART:20261108T110000Z", lines);
        Assert.Contains("DTEND:20261108T120000Z", lines);
        Assert.Contains("SUMMARY:CIB meets Oltob", lines);
        Assert.Contains("LOCATION:Conference Room 1\\, Hilton", lines);
        Assert.Contains(lines, line => line.StartsWith("DESCRIPTION:Restaurants meeting at", StringComparison.Ordinal)
            && line.EndsWith("\\nNotes: Bring the menu\\; samples\\, too", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Long_lines_are_folded_without_breaking_any_character()
    {
        var notes = string.Concat(Enumerable.Repeat("اجتماع مهم جدا ", 12));
        var invite = (await Invites.MeetingAsync(await BookAt(14, notes)))!;

        var rawLines = invite.Content.Split("\r\n");
        Assert.EndsWith("END:VCALENDAR\r\n", invite.Content, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', invite.Content.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.All(rawLines, line => Assert.True(Encoding.UTF8.GetByteCount(line) <= 75, line));
        Assert.Contains(Unfold(invite.Content), line => line.EndsWith($"Notes: {notes.Trim()}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cancelled_meetings_have_no_invite()
    {
        var id = await BookAt(13);
        await _db.Get<IReservationService>().CancelAsync(id, "Venue changed");

        Assert.Null(await Invites.MeetingAsync(id));
        Assert.Null(await Invites.InvestorAgendaAsync(_brief.CibId));
    }

    [Fact]
    public async Task An_agenda_holds_every_confirmed_meeting()
    {
        var other = await _db.PresenterAsync("Koshary Kitchen", Window(_brief.Restaurants, 13, 16));
        await BookAt(13);
        await _db.Get<IBookingService>().BookAsync(new BookingRequest(_brief.CibId, other, _brief.Restaurants, await _db.SlotIdAsync(_brief.Room1Id, 14)));

        var agenda = (await Invites.InvestorAgendaAsync(_brief.CibId))!;

        Assert.Equal("CIB agenda.ics", agenda.FileName);
        Assert.Equal(2, Unfold(agenda.Content).Count(line => line == "BEGIN:VEVENT"));
        Assert.Single(Unfold((await Invites.PresenterAgendaAsync(_brief.OltobId))!.Content), line => line == "BEGIN:VEVENT");
    }

    [Fact]
    public async Task WhatsApp_opens_a_chat_with_the_confirmation_typed_in()
    {
        await BookAt(13);
        var meeting = (await _db.Get<IReservationService>().ListAsync(MeetingQuery.Confirmed)).Single();

        var toInvestor = Invites.WhatsAppLink(meeting, toInvestor: true)!;
        var toPresenter = Invites.WhatsAppLink(meeting, toInvestor: false)!;

        Assert.Equal("https://wa.me/201005550000", toInvestor.GetLeftPart(UriPartial.Path));
        Assert.Equal(
            "Hello CIB, this confirms your Restaurants meeting with Oltob on Sunday 8 November, from 1:00 PM to 2:00 PM, in Conference Room 1 at Hilton. See you there!",
            Message(toInvestor));
        Assert.StartsWith("Hello Oltob, this confirms your Restaurants meeting with CIB", Message(toPresenter), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_meeting_on_the_second_day_is_dated_that_day_everywhere()
    {
        var id = await BookOnNextDayAsync();
        var meeting = Assert.Single(await _db.Get<IReservationService>().ListAsync(new MeetingQuery { ReservationId = id }));

        var lines = Unfold((await Invites.MeetingAsync(id))!.Content);

        // 10 AM in Cairo on Monday 9 November is 08:00 UTC.
        Assert.Contains("DTSTART:20261109T080000Z", lines);
        Assert.Contains("DTEND:20261109T090000Z", lines);
        Assert.Contains("on Monday 9 November, from 10:00 AM to 11:00 AM", Message(Invites.WhatsAppLink(meeting, toInvestor: true)!), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Email_writes_a_formal_confirmation_to_whoever_has_an_address()
    {
        var id = await BookOnNextDayAsync();
        var meeting = Assert.Single(await _db.Get<IReservationService>().ListAsync(new MeetingQuery { ReservationId = id }));
        var calendar = new Uri("https://events.example/meetings/1/invite.ics");

        var email = Invites.EmailLink(meeting, toInvestor: true, calendar)!;
        var (subject, body) = MailParts(email);

        Assert.Equal("mailto:deals@beltone.example", email.AbsoluteUri[..email.AbsoluteUri.IndexOf('?', StringComparison.Ordinal)]);
        Assert.Equal("Meeting confirmation: Beltone and Fawry, Monday 9 November at 10:00 AM", subject);
        Assert.Equal(
            [
                "Dear Beltone,",
                string.Empty,
                "We are pleased to confirm your Finance meeting with Fawry at EFG Holding investor meetings.",
                string.Empty,
                "Date: Monday 9 November 2026",
                "Time: 10:00 AM to 11:00 AM (Cairo time)",
                "Venue: Conference Room 1, Hilton",
                "Sector: Finance",
                string.Empty,
                "To add the meeting to your calendar, open https://events.example/meetings/1/invite.ics",
                string.Empty,
                "Should anything change, we will let you know right away. We look forward to welcoming you.",
                string.Empty,
                "Kind regards,",
                "The EFG Holding Events team",
            ],
            body.Split("\r\n"));
        Assert.Null(Invites.EmailLink(meeting, toInvestor: false)); // Fawry gave no email.
    }

    [Theory]
    [InlineData("+201005550101", "201005550101")]
    [InlineData("01005550101", "201005550101")]
    [InlineData("00971501234567", "971501234567")]
    [InlineData("201005550101", "201005550101")]
    public void WhatsApp_numbers_are_international(string mobile, string expected)
    {
        var meeting = new MeetingSummary(
            1, new TimeRange(At(13), At(14)), 1, "Hilton", 1, "Conference Room 1", 1, "Restaurants",
            1, "CIB", mobile, 2, "Oltob", "+201005550000", ReservationStatus.Confirmed, null, DateTime.UtcNow, null, null);

        Assert.Equal($"https://wa.me/{expected}", Invites.WhatsAppLink(meeting, toInvestor: true)!.GetLeftPart(UriPartial.Path));
    }

    [Fact]
    public void WhatsApp_is_not_offered_for_a_landline()
    {
        var meeting = new MeetingSummary(
            1, new TimeRange(At(13), At(14)), 1, "Hilton", 1, "Conference Room 1", 1, "Restaurants",
            1, "CIB", "+20235679700", 2, "Oltob", "+201005550000", ReservationStatus.Confirmed, null, DateTime.UtcNow, null, null);

        Assert.Null(Invites.WhatsAppLink(meeting, toInvestor: true));
        Assert.NotNull(Invites.WhatsAppLink(meeting, toInvestor: false));
    }

    // Beltone (with an email address) meets Fawry (without one) at 10 AM on the event's second day.
    private async Task<int> BookOnNextDayAsync()
    {
        await _db.SlotsAsync(_brief.Room1Id, NextDay, 10);
        var investor = Person("Beltone", Window(_brief.Finance, 9, 12, NextDay));
        investor.Email = "deals@beltone.example";
        var beltone = (await _db.Get<IParticipantService<Investor>>().CreateAsync(investor)).Value;
        var fawry = await _db.PresenterAsync("Fawry", Window(_brief.Finance, 9, 12, NextDay));
        var slot = await _db.SlotIdAsync(_brief.Room1Id, 10, NextDay);
        return (await _db.Get<IBookingService>().BookAsync(new BookingRequest(beltone, fawry, _brief.Finance, slot))).Value;
    }

    private static (string Subject, string Body) MailParts(Uri email)
    {
        var parts = email.AbsoluteUri[(email.AbsoluteUri.IndexOf('?', StringComparison.Ordinal) + 1)..]
            .Split('&')
            .Select(part => part.Split('=', 2))
            .ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1]));
        return (parts["subject"], parts["body"]);
    }

    private async Task<int> BookAt(int hour, string? notes = null)
    {
        var slot = await _db.SlotIdAsync(_brief.Room1Id, hour);
        return (await _db.Get<IBookingService>().BookAsync(new BookingRequest(_brief.CibId, _brief.OltobId, _brief.Restaurants, slot, notes))).Value;
    }

    // Undoes line folding: a line break followed by a space carries on the line before.
    private static string[] Unfold(string content) =>
        content.Replace("\r\n ", string.Empty, StringComparison.Ordinal).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    private static string Message(Uri link) => Uri.UnescapeDataString(link.Query["?text=".Length..]);
}
