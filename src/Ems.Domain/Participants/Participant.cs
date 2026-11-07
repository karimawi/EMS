using Ems.Domain.Common;
using Ems.Domain.Organizations;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Domain.Participants;

/// <summary>
/// Someone who comes to meetings. We describe investors and presenters in exactly the same way (contact details,
/// plus the sectors they want to talk about and when), so they share this base class and all of its rules.
/// </summary>
public abstract class Participant : Organization
{
    public const int NameMaxLength = 150;
    public const int MobileMaxLength = 20;
    public const int EmailMaxLength = 254;

    private readonly List<SectorAvailability> _availability = [];
    private readonly List<Reservation> _reservations = [];

    protected Participant()
    {
    }

    protected Participant(string name, string mobile, string? email, string? website) =>
        UpdateContact(name, mobile, email, website);

    public string Name { get; private set; } = null!;

    public string Mobile { get; private set; } = null!;

    public string? Email { get; private set; }

    /// <summary>
    /// Changes whenever the participant does, bookings included. EF Core uses it as an optimistic concurrency token,
    /// so if two people try to book the same person at the same moment, only one of them gets through.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    public IReadOnlyCollection<SectorAvailability> Availability => _availability.AsReadOnly();

    /// <summary>Every reservation this participant is part of, including the cancelled ones.</summary>
    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

    public IEnumerable<SectorWindow> Windows => _availability.Select(availability => availability.Window);

    public void UpdateContact(string name, string mobile, string? email, string? website)
    {
        Name = Text.Required(name, "Name", NameMaxLength);
        Mobile = Text.Phone(mobile, "Mobile", MobileMaxLength) ?? throw new DomainException("Mobile is required.");
        Email = Text.Optional(email, "Email", EmailMaxLength);
        SetWebsite(website);
        RenewConcurrencyStamp();
    }

    /// <summary>Replaces the participant's sector availability.</summary>
    /// <param name="windows">The new windows. Overlapping or touching windows for the same sector get merged.</param>
    /// <param name="confirmedMeetings">
    /// Their confirmed meetings. Each one still has to fit inside a window for its sector, or the change would quietly
    /// break a booking.
    /// </param>
    public void SetAvailability(IEnumerable<SectorWindow> windows, IEnumerable<BookedMeeting> confirmedMeetings)
    {
        ArgumentNullException.ThrowIfNull(confirmedMeetings);

        var normalized = SectorWindow.Normalize(windows);
        if (normalized.Count == 0)
        {
            throw new DomainException("At least one sector availability window is required.");
        }

        var tooShort = normalized.FirstOrDefault(window => window.Time.Duration < MeetingPolicy.Duration);
        if (tooShort is not null)
        {
            throw new DomainException(
                $"The window {tooShort.Time.ToDisplayStringWithDay()} is shorter than a {MeetingPolicy.Duration.TotalMinutes:0}-minute meeting.");
        }

        var stranded = confirmedMeetings.FirstOrDefault(meeting => !normalized.Any(window => window.Covers(meeting.SectorId, meeting.Time)));
        if (stranded is not null)
        {
            throw new DomainException(
                $"The confirmed meeting on {stranded.Time.ToDisplayStringWithDay()} would no longer fit the availability for its sector. Cancel it first.");
        }

        _availability.Clear();
        _availability.AddRange(normalized.Select(window => new SectorAvailability(window)));
        RenewConcurrencyStamp();
    }

    /// <summary>Marks the participant as changed, so anyone still holding the old stamp fails when they save.</summary>
    internal void RenewConcurrencyStamp() => ConcurrencyStamp = Guid.NewGuid();

    // A new website or icon is a change like any other, so a stale form can't quietly undo it.
    protected override void WebsiteOrIconChanged() => RenewConcurrencyStamp();
}
