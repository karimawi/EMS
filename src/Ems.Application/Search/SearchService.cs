using Ems.Application.Abstractions;
using Ems.Application.Hotels;
using Ems.Application.Participants;
using Ems.Application.Reservations;
using Ems.Application.Sectors;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Search;

/// <summary>Search across the whole event, for the command palette.</summary>
public interface ISearchService
{
    /// <summary>Everything searchable, to search as people type.</summary>
    Task<SearchIndex> LoadAsync(CancellationToken cancellationToken = default);
}

internal sealed class SearchService(
    IEmsDbContextFactory dbFactory,
    IParticipantService<Investor> investors,
    IParticipantService<Presenter> presenters,
    IHotelService hotels,
    ISectorService sectors,
    IReservationService reservations) : ISearchService
{
    public async Task<SearchIndex> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var rooms = await db.ConferenceRooms
            .Select(room => new { room.Id, room.Name, room.Capacity, room.HotelId, HotelName = room.Hotel.Name })
            .ToListAsync(cancellationToken);

        List<SearchIndex.Entry> entries = [];
        entries.AddRange(People(SearchKind.Investor, "Investor", await investors.ListAsync(cancellationToken)));
        entries.AddRange(People(SearchKind.Presenter, "Presenter", await presenters.ListAsync(cancellationToken)));
        entries.AddRange((await reservations.ListAsync(MeetingQuery.Confirmed, cancellationToken)).Select(meeting => new SearchIndex.Entry(
            new SearchHit(
                SearchKind.Meeting,
                meeting.Id,
                $"{meeting.InvestorName} meets {meeting.PresenterName}",
                $"{meeting.Time.ToDisplayStringWithDay()} · {meeting.SectorName} · {meeting.HotelName}, {meeting.RoomName}",
                Filter: $"{meeting.InvestorName} {meeting.PresenterName}"),
            Join(meeting.InvestorName, meeting.PresenterName, meeting.SectorName, meeting.HotelName, meeting.RoomName, meeting.Time.Day.ToLongDisplayString()),
            meeting.Time)));
        entries.AddRange((await hotels.ListAsync(cancellationToken)).Select(hotel => new SearchIndex.Entry(
            new SearchHit(SearchKind.Hotel, hotel.Id, hotel.Name, $"Hotel · {hotel.City} · {Plural(hotel.RoomCount, "room")}", hotel.IconId),
            Join(hotel.Name, hotel.City))));
        entries.AddRange(rooms.Select(room => new SearchIndex.Entry(
            new SearchHit(SearchKind.Room, room.Id, room.Name, $"Room at {room.HotelName} · {room.Capacity} seats", HotelId: room.HotelId),
            Join(room.Name, room.HotelName))));
        entries.AddRange((await sectors.ListAsync(cancellationToken)).Select(sector => new SearchIndex.Entry(
            new SearchHit(SearchKind.Sector, sector.Id, sector.Name, "Sector", SectorIcon: sector.Icon),
            sector.Name)));
        return new SearchIndex(entries);
    }

    private static IEnumerable<SearchIndex.Entry> People(SearchKind kind, string role, IEnumerable<ParticipantSummary> people) =>
        people.Select(person => new SearchIndex.Entry(
            new SearchHit(kind, person.Id, person.Name, $"{role} · {string.Join(", ", person.SectorNames)}", person.IconId),
            Join([person.Name, person.Mobile, person.Email, person.Website, .. person.SectorNames])));

    private static string Join(params IEnumerable<string?> parts) => string.Join(' ', parts.Where(part => !string.IsNullOrEmpty(part)));

    private static string Plural(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
