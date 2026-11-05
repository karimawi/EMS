using Ems.Domain.Common;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;

namespace Ems.Domain.Participants;

/// <summary>
/// Someone who attends meetings. Investors and presenters are described identically: contact details plus the
/// sectors they want to meet about and when, so both derive from this type and share every rule.
/// </summary>
public abstract class Participant : Entity
{
    public const int NameMaxLength = 150;
    public const int MobileMaxLength = 20;
    public const int EmailMaxLength = 254;

    private readonly List<SectorAvailability> _availability = [];
    private readonly List<Reservation> _reservations = [];

    protected Participant()
    {
    }

    protected Participant(string name, string mobile, string? email) => UpdateContact(name, mobile, email);

    public string Name { get; private set; } = null!;

    public string Mobile { get; private set; } = null!;

    public string? Email { get; private set; }

    /// <summary>
    /// Renewed on every change to the participant, bookings included. EF Core uses it as an optimistic-concurrency
    /// token, so two sessions racing to book the same person at the same time cannot both succeed.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    public IReadOnlyCollection<SectorAvailability> Availability => _availability.AsReadOnly();

    /// <summary>The reservations this participant takes part in, cancelled ones included.</summary>
    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();

    public IEnumerable<SectorWindow> Windows => _availability.Select(availability => availability.Window);

    public void UpdateContact(string name, string mobile, string? email)
    {
        Name = Text.Required(name, "Name", NameMaxLength);
        Mobile = Text.Phone(mobile, "Mobile", MobileMaxLength) ?? throw new DomainException("Mobile is required.");
        Email = Text.Optional(email, "Email", EmailMaxLength);
        RenewConcurrencyStamp();
    }

    /// <summary>Replaces the sector availability windows.</summary>
    /// <param name="windows">The new windows. Overlapping or touching windows of the same sector are merged.</param>
    /// <param name="confirmedMeetings">
    /// The participant's confirmed meetings. Each must remain inside a window of its sector, otherwise the change
    /// would silently invalidate a booking.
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
                $"The window {tooShort.Time} is shorter than a {MeetingPolicy.Duration.TotalMinutes:0}-minute meeting.");
        }

        var stranded = confirmedMeetings.FirstOrDefault(meeting => !normalized.Any(window => window.Covers(meeting.SectorId, meeting.Time)));
        if (stranded is not null)
        {
            throw new DomainException(
                $"The confirmed meeting at {stranded.Time} would no longer fit the availability for its sector. Cancel it first.");
        }

        _availability.Clear();
        _availability.AddRange(normalized.Select(window => new SectorAvailability(window)));
        RenewConcurrencyStamp();
    }

    /// <summary>Marks the participant as changed; a concurrent writer still holding the old stamp will fail to save.</summary>
    internal void RenewConcurrencyStamp() => ConcurrencyStamp = Guid.NewGuid();
}
