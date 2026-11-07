using Ems.Application.Common;
using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Domain.Hotels;
using Ems.Domain.Scheduling;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Ems.Application.Hotels;

public sealed record HotelSummary(
    int Id, string Name, string City, int? StarRating, Guid? IconId, int RoomCount, int SlotCount, int BookedSlotCount)
{
    public double Occupancy => SlotCount == 0 ? 0 : (double)BookedSlotCount / SlotCount;
}

public sealed record HotelDetails(
    int Id,
    string Name,
    string City,
    string? Address,
    string? Phone,
    string? Email,
    int? StarRating,
    SavedIcons Icons,
    IReadOnlyList<RoomDetails> Rooms)
{
    public string? Website => Icons.Website;

    /// <summary>The icon to show: their own upload if there is one, otherwise the one from their website.</summary>
    public Guid? IconId => Icons.CustomIconId ?? Icons.DetectedIconId;
}

public sealed record RoomDetails(int Id, string Name, int Capacity, IReadOnlyList<SlotDetails> Slots);

/// <summary>A slot, plus the confirmed meeting in it if it's taken.</summary>
public sealed record SlotDetails(int Id, TimeRange Time, SlotBooking? Booking)
{
    public bool IsOccupied => Booking is not null;
}

public sealed record SlotBooking(int ReservationId, string InvestorName, string PresenterName, string SectorName);

/// <summary>How many of the requested slots were added, and which ones, with their days, we skipped because they overlap existing slots.</summary>
public sealed record SlotBatchResult(int Added, IReadOnlyList<TimeRange> Skipped);

public sealed class HotelInput : IIconForm
{
    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public int? StarRating { get; set; }

    public string? Website { get; set; }

    public IconImage? UploadedIcon { get; set; }

    public bool UseDetectedIcon { get; set; }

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
            Website = hotel.Website,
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
    public HotelInputValidator(IOptions<EventOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var region = PhoneRules.RegionForDialCode(options.Value.CountryCode);

        RuleFor(input => input.Name).NotEmpty().WithMessage("Enter the hotel's name.").MaximumLength(Hotel.NameMaxLength);
        RuleFor(input => input.City).NotEmpty().WithMessage("Enter the city.").MaximumLength(Hotel.CityMaxLength);
        RuleFor(input => input.Address).MaximumLength(Hotel.AddressMaxLength);
        RuleFor(input => input.Phone)
            .Custom((phone, context) =>
            {
                if (PhoneRules.Check(phone, region, mobile: false).Problem is { } problem)
                {
                    context.AddFailure(problem);
                }
            })
            .When(input => !string.IsNullOrWhiteSpace(input.Phone));
        RuleFor(input => input.Email)
            .EmailAddress().MaximumLength(Hotel.EmailMaxLength)
            .When(input => !string.IsNullOrWhiteSpace(input.Email));
        RuleFor(input => input.StarRating).InclusiveBetween(Hotel.MinStarRating, Hotel.MaxStarRating);
        RuleFor(input => input.Website)
            .Must(ContactRules.IsValidWebsite).WithMessage(ContactRules.WebsiteHint)
            .When(input => !string.IsNullOrWhiteSpace(input.Website));
    }
}

public sealed class RoomInputValidator : AbstractValidator<RoomInput>
{
    public RoomInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().WithMessage("Enter the room's name.").MaximumLength(ConferenceRoom.NameMaxLength);
        RuleFor(input => input.Capacity).InclusiveBetween(ConferenceRoom.MinCapacity, ConferenceRoom.MaxCapacity);
    }
}
