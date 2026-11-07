using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Lets the event run over several days. Every room slot and every hour a participant gives is on a day, and the
    /// reporting objects carry the day and can filter by it. Anything that existed before gets the day the migration
    /// runs, which is what the app took it to mean until now.
    /// </summary>
    public partial class EventDays : Migration
    {
        private static readonly string[] DayTables = ["RoomSlots", "InvestorAvailability", "PresenterAvailability"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RoomSlots_ConferenceRoomId_StartTime",
                table: "RoomSlots");

            foreach (var table in DayTables)
            {
                // Added empty, filled in, then made required, so no default constraint is left behind on the column.
                migrationBuilder.AddColumn<DateOnly>(
                    name: "Date",
                    table: table,
                    type: "date",
                    nullable: true);

                // In EXEC, so it compiles once the column is there: deployment scripts run a migration as one batch.
                migrationBuilder.Sql($"EXEC(N'UPDATE dbo.[{table}] SET [Date] = CONVERT(date, SYSDATETIME()) WHERE [Date] IS NULL;');");

                migrationBuilder.AlterColumn<DateOnly>(
                    name: "Date",
                    table: table,
                    type: "date",
                    nullable: false,
                    oldClrType: typeof(DateOnly),
                    oldType: "date",
                    oldNullable: true);
            }

            migrationBuilder.CreateIndex(
                name: "IX_RoomSlots_ConferenceRoomId_Date_StartTime",
                table: "RoomSlots",
                columns: new[] { "ConferenceRoomId", "Date", "StartTime" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoomSlots_Date_StartTime",
                table: "RoomSlots",
                columns: new[] { "Date", "StartTime" });

            migrationBuilder.Sql(Module(MeetingScheduleView(withDay: true)));
            migrationBuilder.Sql(Module(MeetingScheduleProcedure(withDay: true)));
            migrationBuilder.Sql(Module(EventKpisProcedure(withDay: true)));
            migrationBuilder.Sql(Module(SectorInterestProcedure(withDay: true)));

            // The report's day picker: every day with a room slot, after an "all days" choice.
            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_DayOptions
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT MeetingDate, DayLabel
                    FROM (
                        SELECT CAST(NULL AS DATE) AS MeetingDate, N'(All days)' AS DayLabel, 0 AS SortGroup
                        UNION ALL
                        SELECT days.[Date], FORMAT(days.[Date], N'dddd d MMMM yyyy', N'en-US'), 1
                        FROM (SELECT DISTINCT [Date] FROM dbo.RoomSlots) AS days
                    ) AS options
                    ORDER BY SortGroup, MeetingDate;
                END;
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_DayOptions;");
            migrationBuilder.Sql(Module(SectorInterestProcedure(withDay: false)));
            migrationBuilder.Sql(Module(EventKpisProcedure(withDay: false)));
            migrationBuilder.Sql(Module(MeetingScheduleProcedure(withDay: false)));
            migrationBuilder.Sql(Module(MeetingScheduleView(withDay: false)));

            migrationBuilder.DropIndex(
                name: "IX_RoomSlots_ConferenceRoomId_Date_StartTime",
                table: "RoomSlots");

            migrationBuilder.DropIndex(
                name: "IX_RoomSlots_Date_StartTime",
                table: "RoomSlots");

            foreach (var table in DayTables)
            {
                migrationBuilder.DropColumn(
                    name: "Date",
                    table: table);
            }

            // Without days, the same hour on two days would be a duplicate. Keep the earliest of each.
            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT Id, ROW_NUMBER() OVER (PARTITION BY ConferenceRoomId, StartTime ORDER BY Id) AS Position
                    FROM dbo.RoomSlots
                )
                DELETE FROM dbo.RoomSlots WHERE Id IN (SELECT Id FROM ranked WHERE Position > 1);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_RoomSlots_ConferenceRoomId_StartTime",
                table: "RoomSlots",
                columns: new[] { "ConferenceRoomId", "StartTime" },
                unique: true);
        }

        // The view and procedures as MeetingOutcomes made them, plus the day when asked for.
        private static string MeetingScheduleView(bool withDay) => $"""
            CREATE OR ALTER VIEW rpt.vw_MeetingSchedule
            AS
            SELECT
                r.Id         AS ReservationId,
                h.Id         AS HotelId,
                h.Name       AS HotelName,
                h.City       AS HotelCity,
                cr.Id        AS ConferenceRoomId,
                cr.Name      AS ConferenceRoomName,{(withDay ? "\n    rs.[Date]    AS MeetingDate," : string.Empty)}
                rs.StartTime,
                rs.EndTime,
                s.Id         AS SectorId,
                s.Name       AS SectorName,
                i.Id         AS InvestorId,
                i.Name       AS InvestorName,
                i.Mobile     AS InvestorMobile,
                p.Id         AS PresenterId,
                p.Name       AS PresenterName,
                p.Mobile     AS PresenterMobile,
                r.Notes,
                r.CreatedAtUtc,
                r.Outcome,
                CASE r.Outcome
                    WHEN N'CheckedIn'    THEN N'Checked in'
                    WHEN N'DealInterest' THEN N'Deal interest'
                    WHEN N'FollowUp'     THEN N'Follow-up requested'
                    WHEN N'NoMatch'      THEN N'No match'
                    ELSE N'Scheduled'
                END AS OutcomeLabel
            FROM dbo.Reservations    AS r
            JOIN dbo.RoomSlots       AS rs ON rs.Id = r.RoomSlotId
            JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
            JOIN dbo.Hotels          AS h  ON h.Id  = cr.HotelId
            JOIN dbo.Sectors         AS s  ON s.Id  = r.SectorId
            JOIN dbo.Investors       AS i  ON i.Id  = r.InvestorId
            JOIN dbo.Presenters      AS p  ON p.Id  = r.PresenterId
            WHERE r.Status = N'Confirmed';
            """;

        private static string MeetingScheduleProcedure(bool withDay) => withDay
            ? """
                CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
                    @HotelId     INT  = NULL,
                    @SectorId    INT  = NULL,
                    @MeetingDate DATE = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT
                        ReservationId, HotelId, HotelName, HotelCity, ConferenceRoomId, ConferenceRoomName,
                        MeetingDate, StartTime, EndTime, SectorName,
                        InvestorName, InvestorMobile, PresenterName, PresenterMobile, Notes, Outcome, OutcomeLabel
                    FROM rpt.vw_MeetingSchedule
                    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                      AND (@SectorId IS NULL OR SectorId = @SectorId)
                      AND (@MeetingDate IS NULL OR MeetingDate = @MeetingDate)
                    ORDER BY MeetingDate, HotelName, ConferenceRoomName, StartTime
                    OPTION (RECOMPILE); -- every filter is optional, so plan for the values we actually got
                END;
                """
            : """
                CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
                    @HotelId  INT = NULL,
                    @SectorId INT = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT
                        ReservationId, HotelId, HotelName, HotelCity, ConferenceRoomId, ConferenceRoomName,
                        StartTime, EndTime, SectorName,
                        InvestorName, InvestorMobile, PresenterName, PresenterMobile, Notes, Outcome, OutcomeLabel
                    FROM rpt.vw_MeetingSchedule
                    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                      AND (@SectorId IS NULL OR SectorId = @SectorId)
                    ORDER BY HotelName, ConferenceRoomName, StartTime
                    OPTION (RECOMPILE); -- both filters are optional, so plan for the values we actually got
                END;
                """;

        // One row: room-hours offered and booked, and how the meetings went.
        private static string EventKpisProcedure(bool withDay) => $"""
            CREATE OR ALTER PROCEDURE rpt.usp_EventKpis
                @HotelId INT = NULL{(withDay ? ",\n    @MeetingDate DATE = NULL" : string.Empty)}
            AS
            BEGIN
                SET NOCOUNT ON;

                WITH slots AS (
                    SELECT
                        DATEDIFF(MINUTE, rs.StartTime, rs.EndTime) / 60.0 AS RoomHours,
                        CASE WHEN EXISTS (
                            SELECT 1 FROM dbo.Reservations AS r WHERE r.RoomSlotId = rs.Id AND r.Status = N'Confirmed'
                        ) THEN 1 ELSE 0 END AS IsBooked
                    FROM dbo.RoomSlots       AS rs
                    JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
                    WHERE (@HotelId IS NULL OR cr.HotelId = @HotelId){(withDay ? "\n          AND (@MeetingDate IS NULL OR rs.[Date] = @MeetingDate)" : string.Empty)}
                ),
                hours AS (
                    SELECT ISNULL(SUM(RoomHours), 0) AS Total, ISNULL(SUM(RoomHours * IsBooked), 0) AS Booked FROM slots
                ),
                meetings AS (
                    SELECT
                        COUNT(*) AS Meetings,
                        ISNULL(SUM(CASE WHEN Outcome <> N'Scheduled' THEN 1 ELSE 0 END), 0) AS Held,
                        ISNULL(SUM(CASE WHEN Outcome = N'DealInterest' THEN 1 ELSE 0 END), 0) AS DealInterest,
                        ISNULL(SUM(CASE WHEN Outcome = N'FollowUp' THEN 1 ELSE 0 END), 0) AS FollowUps,
                        ISNULL(SUM(CASE WHEN Outcome = N'NoMatch' THEN 1 ELSE 0 END), 0) AS NoMatch
                    FROM rpt.vw_MeetingSchedule
                    WHERE (@HotelId IS NULL OR HotelId = @HotelId){(withDay ? "\n      AND (@MeetingDate IS NULL OR MeetingDate = @MeetingDate)" : string.Empty)}
                )
                SELECT
                    CAST(hours.Total AS DECIMAL(9, 1))  AS TotalRoomHours,
                    CAST(hours.Booked AS DECIMAL(9, 1)) AS BookedRoomHours,
                    CAST(ISNULL(hours.Booked / NULLIF(hours.Total, 0), 0) AS DECIMAL(5, 4)) AS RoomUtilization,
                    meetings.Meetings, meetings.Held, meetings.DealInterest, meetings.FollowUps, meetings.NoMatch
                FROM hours CROSS JOIN meetings
                OPTION (RECOMPILE);
            END;
            """;

        // Per sector, how the meetings went. Interest is a deal or a follow-up, out of the meetings with a result.
        private static string SectorInterestProcedure(bool withDay) => $"""
            CREATE OR ALTER PROCEDURE rpt.usp_SectorInterest
                @HotelId INT = NULL{(withDay ? ",\n    @MeetingDate DATE = NULL" : string.Empty)}
            AS
            BEGIN
                SET NOCOUNT ON;

                SELECT
                    SectorId,
                    SectorName,
                    COUNT(*) AS Meetings,
                    SUM(CASE WHEN Outcome <> N'Scheduled' THEN 1 ELSE 0 END)    AS Held,
                    SUM(CASE WHEN Outcome = N'DealInterest' THEN 1 ELSE 0 END)  AS DealInterest,
                    SUM(CASE WHEN Outcome = N'FollowUp' THEN 1 ELSE 0 END)      AS FollowUps,
                    SUM(CASE WHEN Outcome = N'NoMatch' THEN 1 ELSE 0 END)       AS NoMatch,
                    CAST(
                        SUM(CASE WHEN Outcome IN (N'DealInterest', N'FollowUp') THEN 1.0 ELSE 0 END)
                        / NULLIF(SUM(CASE WHEN Outcome IN (N'DealInterest', N'FollowUp', N'NoMatch') THEN 1 ELSE 0 END), 0)
                        AS DECIMAL(5, 4)) AS InterestRate
                FROM rpt.vw_MeetingSchedule
                WHERE (@HotelId IS NULL OR HotelId = @HotelId){(withDay ? "\n  AND (@MeetingDate IS NULL OR MeetingDate = @MeetingDate)" : string.Empty)}
                GROUP BY SectorId, SectorName
                ORDER BY DealInterest DESC, FollowUps DESC, Meetings DESC, SectorName
                OPTION (RECOMPILE);
            END;
            """;

        /// <summary>
        /// SQL Server wants each view and procedure in a batch of its own. Wrapping them in EXEC keeps that true even
        /// when EF puts the statement inside an IF block, which it does in idempotent deployment scripts.
        /// </summary>
        private static string Module(string sql) => $"EXEC(N'{sql.Replace("'", "''", StringComparison.Ordinal)}');";
    }
}
