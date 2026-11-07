using Ems.Domain.Common;
using Ems.Domain.Scheduling;

namespace Ems.Domain.Hotels;

/// <summary>A room in a hotel that can be booked in one-hour slots.</summary>
public sealed class ConferenceRoom : Entity
{
    public const int NameMaxLength = 100;

    /// <summary>Every meeting needs at least two seats: one for the investor, one for the presenter.</summary>
    public const int MinCapacity = 2;

    public const int MaxCapacity = 2000;

    private readonly List<RoomSlot> _slots = [];

    private ConferenceRoom()
    {
    }

    internal ConferenceRoom(string name, int capacity) => Update(name, capacity);

    public int HotelId { get; private set; }

    public Hotel Hotel { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public int Capacity { get; private set; }

    public IReadOnlyCollection<RoomSlot> Slots => _slots.AsReadOnly();

    /// <summary>True if a slot at <paramref name="time"/> wouldn't overlap any slot the room already has.</summary>
    public bool CanHost(TimeRange time) => !_slots.Exists(slot => slot.Time.Overlaps(time));

    /// <summary>Adds a one-hour slot on <paramref name="day"/> starting at <paramref name="start"/>.</summary>
    public RoomSlot AddSlot(DateOnly day, TimeOnly start)
    {
        var time = TimeRange.StartingAt(day, start, MeetingPolicy.Duration);
        var clash = _slots.Find(slot => slot.Time.Overlaps(time));
        if (clash is not null)
        {
            throw new DomainException($"{Name} already has the slot {clash.Time} on {day.ToLongDisplayString()}, which overlaps {time}.");
        }

        var slot = new RoomSlot(time);
        _slots.Add(slot);
        return slot;
    }

    public void RemoveSlot(int slotId)
    {
        var slot = _slots.Find(s => s.Id == slotId) ?? throw new DomainException($"{Name} has no slot #{slotId}.");
        _slots.Remove(slot);
    }

    internal static string NormalizeName(string name) => Text.Required(name, "Room name", NameMaxLength);

    internal void Update(string name, int capacity)
    {
        if (capacity is < MinCapacity or > MaxCapacity)
        {
            throw new DomainException($"Room capacity must be between {MinCapacity} and {MaxCapacity}.");
        }

        Name = NormalizeName(name);
        Capacity = capacity;
    }
}
