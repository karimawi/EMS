using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// How each meeting went (checked in, deal interest, follow-up or no match), and the reporting objects that turn it
    /// into the KPIs on the SSRS report: room utilization and the sectors drawing the most interest.
    /// </summary>
    public partial class MeetingOutcomes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Outcome",
                table: "Reservations",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Scheduled");

            migrationBuilder.AddColumn<DateTime>(
                name: "OutcomeRecordedAtUtc",
                table: "Reservations",
                type: "datetime2(3)",
                precision: 3,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservations_CancelledOutcome",
                table: "Reservations",
                sql: "[Status] = 'Confirmed' OR [Outcome] = 'Scheduled'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservations_Outcome",
                table: "Reservations",
                sql: "[Outcome] IN ('Scheduled', 'CheckedIn', 'DealInterest', 'FollowUp', 'NoMatch')");

            migrationBuilder.Sql(Module(MeetingScheduleView(withOutcome: true)));
            migrationBuilder.Sql(Module(MeetingScheduleProcedure(withOutcome: true)));

            // One row: room-hours offered and booked, and how the meetings went.
            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_EventKpis
                    @HotelId INT = NULL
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
                        WHERE @HotelId IS NULL OR cr.HotelId = @HotelId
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
                        WHERE @HotelId IS NULL OR HotelId = @HotelId
                    )
                    SELECT
                        CAST(hours.Total AS DECIMAL(9, 1))  AS TotalRoomHours,
                        CAST(hours.Booked AS DECIMAL(9, 1)) AS BookedRoomHours,
                        CAST(ISNULL(hours.Booked / NULLIF(hours.Total, 0), 0) AS DECIMAL(5, 4)) AS RoomUtilization,
                        meetings.Meetings, meetings.Held, meetings.DealInterest, meetings.FollowUps, meetings.NoMatch
                    FROM hours CROSS JOIN meetings
                    OPTION (RECOMPILE);
                END;
                """));

            // Per sector, how the meetings went. Interest is a deal or a follow-up, out of the meetings with a result.
            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_SectorInterest
                    @HotelId INT = NULL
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
                    WHERE @HotelId IS NULL OR HotelId = @HotelId
                    GROUP BY SectorId, SectorName
                    ORDER BY DealInterest DESC, FollowUps DESC, Meetings DESC, SectorName
                    OPTION (RECOMPILE);
                END;
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_SectorInterest;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_EventKpis;");
            migrationBuilder.Sql(Module(MeetingScheduleProcedure(withOutcome: false)));
            migrationBuilder.Sql(Module(MeetingScheduleView(withOutcome: false)));

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservations_CancelledOutcome",
                table: "Reservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservations_Outcome",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "OutcomeRecordedAtUtc",
                table: "Reservations");
        }

        // The view and procedure as ReportingObjects made them, plus the outcome when asked for.
        private static string MeetingScheduleView(bool withOutcome) => $"""
            CREATE OR ALTER VIEW rpt.vw_MeetingSchedule
            AS
            SELECT
                r.Id         AS ReservationId,
                h.Id         AS HotelId,
                h.Name       AS HotelName,
                h.City       AS HotelCity,
                cr.Id        AS ConferenceRoomId,
                cr.Name      AS ConferenceRoomName,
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
                r.CreatedAtUtc{(withOutcome ? OutcomeColumns : string.Empty)}
            FROM dbo.Reservations    AS r
            JOIN dbo.RoomSlots       AS rs ON rs.Id = r.RoomSlotId
            JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
            JOIN dbo.Hotels          AS h  ON h.Id  = cr.HotelId
            JOIN dbo.Sectors         AS s  ON s.Id  = r.SectorId
            JOIN dbo.Investors       AS i  ON i.Id  = r.InvestorId
            JOIN dbo.Presenters      AS p  ON p.Id  = r.PresenterId
            WHERE r.Status = N'Confirmed';
            """;

        private const string OutcomeColumns = """
            ,
                r.Outcome,
                CASE r.Outcome
                    WHEN N'CheckedIn'    THEN N'Checked in'
                    WHEN N'DealInterest' THEN N'Deal interest'
                    WHEN N'FollowUp'     THEN N'Follow-up requested'
                    WHEN N'NoMatch'      THEN N'No match'
                    ELSE N'Scheduled'
                END AS OutcomeLabel
            """;

        private static string MeetingScheduleProcedure(bool withOutcome) => $"""
            CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
                @HotelId  INT = NULL,
                @SectorId INT = NULL
            AS
            BEGIN
                SET NOCOUNT ON;

                SELECT
                    ReservationId, HotelId, HotelName, HotelCity, ConferenceRoomId, ConferenceRoomName,
                    StartTime, EndTime, SectorName,
                    InvestorName, InvestorMobile, PresenterName, PresenterMobile, Notes{(withOutcome ? ", Outcome, OutcomeLabel" : string.Empty)}
                FROM rpt.vw_MeetingSchedule
                WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                  AND (@SectorId IS NULL OR SectorId = @SectorId)
                ORDER BY HotelName, ConferenceRoomName, StartTime
                OPTION (RECOMPILE); -- both filters are optional, so plan for the values we actually got
            END;
            """;

        /// <summary>
        /// SQL Server wants each view and procedure in a batch of its own. Wrapping them in EXEC keeps that true even
        /// when EF puts the statement inside an IF block, which it does in idempotent deployment scripts.
        /// </summary>
        private static string Module(string sql) => $"EXEC(N'{sql.Replace("'", "''", StringComparison.Ordinal)}');";
    }
}
