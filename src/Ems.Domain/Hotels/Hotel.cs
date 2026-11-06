using Ems.Domain.Common;
using Ems.Domain.Organizations;

namespace Ems.Domain.Hotels;

/// <summary>A venue. Its conference rooms are where the meetings happen.</summary>
public sealed class Hotel : Organization
{
    public const int NameMaxLength = 150;
    public const int CityMaxLength = 80;
    public const int AddressMaxLength = 250;
    public const int PhoneMaxLength = 20;
    public const int EmailMaxLength = 254;
    public const int MinStarRating = 1;
    public const int MaxStarRating = 5;

    private readonly List<ConferenceRoom> _rooms = [];

    private Hotel()
    {
    }

    public Hotel(
        string name,
        string city,
        string? address = null,
        string? phone = null,
        string? email = null,
        int? starRating = null,
        string? website = null) =>
        Update(name, city, address, phone, email, starRating, website);

    public string Name { get; private set; } = null!;

    public string City { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    public int? StarRating { get; private set; }

    public IReadOnlyCollection<ConferenceRoom> Rooms => _rooms.AsReadOnly();

    public void Update(string name, string city, string? address, string? phone, string? email, int? starRating, string? website)
    {
        if (starRating is < MinStarRating or > MaxStarRating)
        {
            throw new DomainException($"The star rating must be between {MinStarRating} and {MaxStarRating}.");
        }

        Name = Text.Required(name, "Hotel name", NameMaxLength);
        City = Text.Required(city, "City", CityMaxLength);
        Address = Text.Optional(address, "Address", AddressMaxLength);
        Phone = Text.Phone(phone, "Phone", PhoneMaxLength);
        Email = Text.Optional(email, "Email", EmailMaxLength);
        StarRating = starRating;
        SetWebsite(website);
    }

    public ConferenceRoom AddRoom(string name, int capacity)
    {
        EnsureRoomNameIsFree(name, except: null);
        var room = new ConferenceRoom(name, capacity);
        _rooms.Add(room);
        return room;
    }

    public void UpdateRoom(int roomId, string name, int capacity)
    {
        var room = FindRoom(roomId);
        EnsureRoomNameIsFree(name, except: room);
        room.Update(name, capacity);
    }

    public void RemoveRoom(int roomId) => _rooms.Remove(FindRoom(roomId));

    private ConferenceRoom FindRoom(int roomId) =>
        _rooms.Find(room => room.Id == roomId) ?? throw new DomainException($"{Name} has no room #{roomId}.");

    private void EnsureRoomNameIsFree(string name, ConferenceRoom? except)
    {
        var normalized = ConferenceRoom.NormalizeName(name);
        if (_rooms.Exists(room => room != except && string.Equals(room.Name, normalized, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"{Name} already has a room named \"{normalized}\".");
        }
    }
}
