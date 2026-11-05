using Ems.Application.Common;
using Ems.Domain.Hotels;
using Ems.Domain.Scheduling;
using FluentValidation;

namespace Ems.Application.Hotels;

public sealed record HotelSummary(int Id, string Name, string City, int? StarRating, int RoomCount, int SlotCount, int BookedSlotCount)
{
    public double Occupancy => SlotCount == 0 ? 0 : (double)BookedSlotCount / SlotCount;
}

public sealed record HotelDetails(
    int Id, string Name, string City, string? Address, string? Phone, string? Email, int? StarRating, IReadOnlyList<RoomDetails> Rooms);

public sealed record RoomDetails(int Id, string Name, int Capacity, IReadOnlyList<SlotDetails> Slots);

/// <summary>A slot and, when it is occupied, the confirmed meeting that occupies it.</summary>
public sealed record SlotDetails(int Id, TimeRange Time, SlotBooking? Booking)
{
    public bool IsOccupied => Booking is not null;
}

public sealed record SlotBooking(int ReservationId, string InvestorName, string PresenterName, string SectorName);

/// <summary>How many requested slots were created, and which were skipped because they overlap existing ones.</summary>
public sealed record SlotBatchResult(int Added, IReadOnlyList<TimeRange> Skipped);

public sealed class HotelInput
{
    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public int? StarRating { get; set; }

    public static HotelInput From(HotelDetails hotel)
    {
        ArgumentNullException.ThrowIfNull(hotel);
        return new()
        {
            Name = hotel.Name,
            City = hotel.City,
            Address = hotel.Address,
            Phone = hotel.Phone,
            Email = hotel.Email,
            StarRating = hotel.StarRating,
        };
    }
}

public sealed class RoomInput
{
    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; } = 10;
}

public sealed class HotelInputValidator : AbstractValidator<HotelInput>
{
    public HotelInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().MaximumLength(Hotel.NameMaxLength);
        RuleFor(input => input.City).NotEmpty().MaximumLength(Hotel.CityMaxLength);
        RuleFor(input => input.Address).MaximumLength(Hotel.AddressMaxLength);
        RuleFor(input => input.Phone)
            .Must(ContactRules.IsValidPhone).WithMessage(ContactRules.PhoneHint)
            .When(input => !string.IsNullOrWhiteSpace(input.Phone));
        RuleFor(input => input.Email)
            .EmailAddress().MaximumLength(Hotel.EmailMaxLength)
            .When(input => !string.IsNullOrWhiteSpace(input.Email));
        RuleFor(input => input.StarRating).InclusiveBetween(Hotel.MinStarRating, Hotel.MaxStarRating);
    }
}

public sealed class RoomInputValidator : AbstractValidator<RoomInput>
{
    public RoomInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().MaximumLength(ConferenceRoom.NameMaxLength);
        RuleFor(input => input.Capacity).InclusiveBetween(ConferenceRoom.MinCapacity, ConferenceRoom.MaxCapacity);
    }
}
