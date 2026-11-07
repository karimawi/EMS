using Ems.Application.Reservations;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using static Ems.Application.Tests.Support.Arrange;

namespace Ems.Application.Tests.Reservations;

public sealed class LobbyBoardTests
{
    private static readonly MeetingSummary[] Day =
    [
        Meeting(1, 10, "Nile Ballroom"),
        Meeting(2, 13, "Conference Room 2"),
        Meeting(3, 13, "Conference Room 1"),
        Meeting(4, 14, "Conference Room 1"),
        Meeting(5, 14, "Conference Room 2", ReservationStatus.Cancelled),
        Meeting(6, 16, "Conference Room 1"),
    ];

    [Fact]
    public void Sorts_the_day_into_now_next_and_later()
    {
        var board = LobbyBoard.At(Day, At(13, 20));

        Assert.Equal([3, 2], board.Now.Select(meeting => meeting.Id));
        Assert.Equal(At(14), board.NextStart);
        Assert.Equal([4], board.Next.Select(meeting => meeting.Id));
        Assert.Equal([6], board.Later.Select(meeting => meeting.Id));
    }

    [Fact]
    public void A_meeting_ending_on_the_hour_is_over_and_the_next_one_is_on()
    {
        var board = LobbyBoard.At(Day, At(14));

        Assert.Equal([4], board.Now.Select(meeting => meeting.Id));
        Assert.Equal(At(16), board.NextStart);
        Assert.Empty(board.Later);
    }

    [Fact]
    public void After_the_last_meeting_there_is_nothing_left_to_show()
    {
        var board = LobbyBoard.At(Day, At(18));

        Assert.Empty(board.Now);
        Assert.Null(board.NextStart);
        Assert.Empty(board.Next);
        Assert.Empty(board.Later);
    }

    private static MeetingSummary Meeting(int id, int hour, string room, ReservationStatus status = ReservationStatus.Confirmed) =>
        new(id, new TimeRange(At(hour), At(hour + 1)), 1, "Hilton", 1, room, 1, "Restaurants",
            1, "CIB", "+201005550101", 2, "Oltob", "+201225550201", status, null, DateTime.UtcNow, null, null);
}
