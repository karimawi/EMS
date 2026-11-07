using System.Linq.Expressions;
using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Domain.Hotels;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ems.Application.Hotels;

public interface IHotelService
{
    Task<IReadOnlyList<HotelSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<HotelDetails?> GetAsync(int hotelId, CancellationToken cancellationToken = default);

    /// <summary>Every hotel with its rooms and slots. This is what the room board draws.</summary>
    Task<IReadOnlyList<HotelDetails>> GetBoardAsync(CancellationToken cancellationToken = default);

    Task<Result<int>> CreateAsync(HotelInput input, CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(int hotelId, HotelInput input, CancellationToken cancellationToken = default);

    /// <summary>Deletes a hotel along with its rooms and slots, unless one of its slots still has a confirmed meeting.</summary>
    Task<Result> DeleteAsync(int hotelId, CancellationToken cancellationToken = default);

    Task<Result<int>> AddRoomAsync(int hotelId, RoomInput input, CancellationToken cancellationToken = default);

    Task<Result> UpdateRoomAsync(int roomId, RoomInput input, CancellationToken cancellationToken = default);

    Task<Result> DeleteRoomAsync(int roomId, CancellationToken cancellationToken = default);

    /// <summary>Adds a one-hour slot for each start time, skipping any that would overlap a slot the room already has.</summary>
    Task<Result<SlotBatchResult>> AddSlotsAsync(
        int roomId, IReadOnlyCollection<DateOnly> days, IReadOnlyCollection<TimeOnly> startTimes, CancellationToken cancellationToken = default);

    Task<Result> DeleteSlotAsync(int slotId, CancellationToken cancellationToken = default);
}

internal sealed class HotelService(
    IEmsDbContextFactory dbFactory,
    IValidator<HotelInput> hotelValidator,
    IValidator<RoomInput> roomValidator,
    IWebsiteIconFinder iconFinder,
    IChangeNotifier notifier,
    TimeProvider clock,
    IOptions<EventOptions> eventOptions,
    ILogger<HotelService> logger) : IHotelService
{
    public async Task<IReadOnlyList<HotelSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.Hotels
            .OrderBy(hotel => hotel.Name)
            .Select(hotel => new HotelSummary(
                hotel.Id,
                hotel.Name,
                hotel.City,
                hotel.StarRating,
                hotel.CustomIconId ?? hotel.DetectedIconId,
                hotel.Rooms.Count,
                hotel.Rooms.SelectMany(room => room.Slots).Count(),
                hotel.Rooms.SelectMany(room => room.Slots)
                    .Count(slot => slot.Reservations.Any(reservation => reservation.Status == ReservationStatus.Confirmed))))
            .ToListAsync(cancellationToken);
    }

    public async Task<HotelDetails?> GetAsync(int hotelId, CancellationToken cancellationToken = default) =>
        (await LoadDetailsAsync(hotel => hotel.Id == hotelId, cancellationToken)).SingleOrDefault();

    public Task<IReadOnlyList<HotelDetails>> GetBoardAsync(CancellationToken cancellationToken = default) =>
        LoadDetailsAsync(_ => true, cancellationToken);

    public async Task<Result<int>> CreateAsync(HotelInput input, CancellationToken cancellationToken = default)
    {
        var validation = await hotelValidator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = new Hotel(input.Name, input.City, input.Address, Phone(input), input.Email, input.StarRating, input.Website);
        if (await db.Hotels.AnyAsync(existing => existing.Name == hotel.Name, cancellationToken))
        {
            return Error.Conflict($"A hotel named \"{hotel.Name}\" already exists.");
        }

        var icons = await OrganizationIcons.ApplyAsync(db, hotel, input, iconFinder, Now, cancellationToken);
        if (!icons.IsSuccess)
        {
            return icons.Error;
        }

        db.Hotels.Add(hotel);
        var saved = await SaveHotelAsync(db, DataArea.Hotels, cancellationToken);
        return saved.IsSuccess ? hotel.Id : saved.Error;
    }

    public async Task<Result> UpdateAsync(int hotelId, HotelInput input, CancellationToken cancellationToken = default)
    {
        var validation = await hotelValidator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = await db.Hotels.FindAsync([hotelId], cancellationToken);
        if (hotel is null)
        {
            return Error.NotFound("The hotel");
        }

        hotel.Update(input.Name, input.City, input.Address, Phone(input), input.Email, input.StarRating, input.Website);
        if (await db.Hotels.AnyAsync(other => other.Id != hotelId && other.Name == hotel.Name, cancellationToken))
        {
            return Error.Conflict($"A hotel named \"{hotel.Name}\" already exists.");
        }

        var icons = await OrganizationIcons.ApplyAsync(db, hotel, input, iconFinder, Now, cancellationToken);
        return icons.IsSuccess ? await SaveHotelAsync(db, DataArea.Hotels, cancellationToken) : icons;
    }

    public async Task<Result> DeleteAsync(int hotelId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = await db.Hotels
            .Include(hotel => hotel.Rooms)
            .ThenInclude(room => room.Slots)
            .SingleOrDefaultAsync(hotel => hotel.Id == hotelId, cancellationToken);
        if (hotel is null)
        {
            return Error.NotFound("The hotel");
        }

        var cleared = await ClearHistoryAsync(
            db, reservation => reservation.RoomSlot.ConferenceRoom.HotelId == hotelId, hotel.Name, cancellationToken);
        if (!cleared.IsSuccess)
        {
            return cleared;
        }

        db.Hotels.Remove(hotel);
        return await SaveHotelAsync(db, DataArea.Hotels | DataArea.Reservations, cancellationToken);
    }

    public async Task<Result<int>> AddRoomAsync(int hotelId, RoomInput input, CancellationToken cancellationToken = default)
    {
        var validation = await roomValidator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = await db.Hotels.Include(hotel => hotel.Rooms).SingleOrDefaultAsync(hotel => hotel.Id == hotelId, cancellationToken);
        if (hotel is null)
        {
            return Error.NotFound("The hotel");
        }

        var room = UnitOfWork.Apply(() => hotel.AddRoom(input.Name, input.Capacity));
        if (!room.IsSuccess)
        {
            return room.Error;
        }

        var saved = await SaveAsync(db, DataArea.Hotels, cancellationToken);
        return saved.IsSuccess ? room.Value.Id : saved.Error;
    }

    public async Task<Result> UpdateRoomAsync(int roomId, RoomInput input, CancellationToken cancellationToken = default)
    {
        var validation = await roomValidator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = await db.Hotels
            .Include(hotel => hotel.Rooms)
            .SingleOrDefaultAsync(hotel => hotel.Rooms.Any(room => room.Id == roomId), cancellationToken);
        if (hotel is null)
        {
            return Error.NotFound("The conference room");
        }

        var updated = UnitOfWork.Apply(() => hotel.UpdateRoom(roomId, input.Name, input.Capacity));
        return updated.IsSuccess ? await SaveAsync(db, DataArea.Hotels, cancellationToken) : updated;
    }

    public async Task<Result> DeleteRoomAsync(int roomId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var hotel = await db.Hotels
            .Include(hotel => hotel.Rooms)
            .ThenInclude(room => room.Slots)
            .SingleOrDefaultAsync(hotel => hotel.Rooms.Any(room => room.Id == roomId), cancellationToken);
        if (hotel is null)
        {
            return Error.NotFound("The conference room");
        }

        var roomName = hotel.Rooms.Single(room => room.Id == roomId).Name;
        var cleared = await ClearHistoryAsync(
            db, reservation => reservation.RoomSlot.ConferenceRoomId == roomId, roomName, cancellationToken);
        if (!cleared.IsSuccess)
        {
            return cleared;
        }

        hotel.RemoveRoom(roomId);
        return await SaveAsync(db, DataArea.Hotels | DataArea.Reservations, cancellationToken);
    }

    public async Task<Result<SlotBatchResult>> AddSlotsAsync(
        int roomId, IReadOnlyCollection<DateOnly> days, IReadOnlyCollection<TimeOnly> startTimes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(startTimes);
        if (days.Count == 0)
        {
            return Error.Validation("Choose at least one day.");
        }

        if (startTimes.Count == 0)
        {
            return Error.Validation("Choose at least one start time.");
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var room = await db.ConferenceRooms.Include(room => room.Slots).SingleOrDefaultAsync(room => room.Id == roomId, cancellationToken);
        if (room is null)
        {
            return Error.NotFound("The conference room");
        }

        var batch = UnitOfWork.Apply(() =>
        {
            var (added, skipped) = (0, new List<TimeRange>());
            foreach (var (day, start) in days.Distinct().Order().SelectMany(day => startTimes.Distinct().Order().Select(start => (day, start))))
            {
                var time = TimeRange.StartingAt(day, start, MeetingPolicy.Duration);
                if (room.CanHost(time))
                {
                    room.AddSlot(day, start);
                    added++;
                }
                else
                {
                    skipped.Add(time);
                }
            }

            return new SlotBatchResult(added, skipped);
        });

        if (!batch.IsSuccess || batch.Value.Added == 0)
        {
            return batch;
        }

        var saved = await SaveAsync(db, DataArea.Hotels, cancellationToken);
        return saved.IsSuccess ? batch : saved.Error;
    }

    public async Task<Result> DeleteSlotAsync(int slotId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var room = await db.ConferenceRooms
            .Include(room => room.Slots)
            .SingleOrDefaultAsync(room => room.Slots.Any(slot => slot.Id == slotId), cancellationToken);
        if (room is null)
        {
            return Error.NotFound("The slot");
        }

        var slot = room.Slots.Single(slot => slot.Id == slotId);
        var cleared = await ClearHistoryAsync(
            db, reservation => reservation.RoomSlotId == slotId, $"The {slot.Time.ToDisplayStringWithDay()} slot", cancellationToken);
        if (!cleared.IsSuccess)
        {
            return cleared;
        }

        room.RemoveSlot(slotId);
        return await SaveAsync(db, DataArea.Hotels | DataArea.Reservations, cancellationToken);
    }

    // Stored in E.164 form, like +20225550101, whatever way it was typed.
    private string? Phone(HotelInput input) =>
        PhoneRules.Normalize(input.Phone, PhoneRules.RegionForDialCode(eventOptions.Value.CountryCode));

    private async Task<IReadOnlyList<HotelDetails>> LoadDetailsAsync(Expression<Func<Hotel, bool>> filter, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);

        var hotels = await db.Hotels
            .Where(filter)
            .OrderBy(hotel => hotel.Name)
            .Select(hotel => new HotelDetails(
                hotel.Id,
                hotel.Name,
                hotel.City,
                hotel.Address,
                hotel.Phone,
                hotel.Email,
                hotel.StarRating,
                new SavedIcons(
                    hotel.Website,
                    hotel.DetectedIconId,
                    db.CompanyIcons.Where(icon => icon.Id == hotel.DetectedIconId).Select(icon => icon.SourceUrl).FirstOrDefault(),
                    hotel.CustomIconId),
                hotel.Rooms
                    .OrderBy(room => room.Name)
                    .Select(room => new RoomDetails(
                        room.Id,
                        room.Name,
                        room.Capacity,
                        room.Slots
                            .OrderBy(slot => slot.Date)
                            .ThenBy(slot => slot.StartTime)
                            .Select(slot => new SlotDetails(slot.Id, new TimeRange(slot.Date, slot.StartTime, slot.EndTime), null))
                            .ToList()))
                    .ToList()))
            .ToListAsync(cancellationToken);

        var hotelIds = hotels.Select(hotel => hotel.Id).ToList();
        var bookings = await db.Reservations
            .Where(reservation => reservation.Status == ReservationStatus.Confirmed
                && hotelIds.Contains(reservation.RoomSlot.ConferenceRoom.HotelId))
            .Select(reservation => new
            {
                reservation.RoomSlotId,
                Booking = new SlotBooking(reservation.Id, reservation.Investor.Name, reservation.Presenter.Name, reservation.Sector.Name),
            })
            .ToDictionaryAsync(row => row.RoomSlotId, row => row.Booking, cancellationToken);

        return
        [
            .. hotels.Select(hotel => hotel with
            {
                Rooms = [.. hotel.Rooms.Select(room => room with
                {
                    Slots = [.. room.Slots.Select(slot => slot with { Booking = bookings.GetValueOrDefault(slot.Id) })],
                })],
            }),
        ];
    }

    /// <summary>
    /// Says no while there are confirmed meetings. Otherwise it clears out the cancelled ones, which would block the delete.
    /// </summary>
    private static async Task<Result> ClearHistoryAsync(
        IEmsDbContext db,
        Expression<Func<Reservation, bool>> scope,
        string subject,
        CancellationToken cancellationToken)
    {
        var history = await db.Reservations.Where(scope).ToListAsync(cancellationToken);
        var confirmed = history.Count(reservation => reservation.Status == ReservationStatus.Confirmed);
        if (confirmed > 0)
        {
            return Error.Conflict($"{subject} still hosts {confirmed} confirmed meeting(s). Cancel them first.");
        }

        db.Reservations.RemoveRange(history);
        return Result.Success();
    }

    // Saving a hotel can leave an old icon behind, so sweep those up once it's in.
    private async Task<Result> SaveHotelAsync(IEmsDbContext db, DataArea area, CancellationToken cancellationToken)
    {
        var saved = await SaveAsync(db, area, cancellationToken);
        if (saved.IsSuccess)
        {
            await CompanyIconCleanup.DeleteUnusedAsync(db, cancellationToken);
        }

        return saved;
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private async Task<Result> SaveAsync(IEmsDbContext db, DataArea area, CancellationToken cancellationToken)
    {
        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (saved.IsSuccess)
        {
            notifier.Publish(area);
        }

        return saved;
    }
}
