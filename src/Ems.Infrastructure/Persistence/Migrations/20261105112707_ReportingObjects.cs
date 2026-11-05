using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The <c>rpt</c> schema: the read model behind the SSRS meeting-schedule report. Reporting reads a view and
    /// stored procedures instead of the tables, so the schema can evolve without breaking deployed reports.
    /// </summary>
    public partial class ReportingObjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema("rpt");

            migrationBuilder.Sql(Module("""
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
                    r.CreatedAtUtc
                FROM dbo.Reservations    AS r
                JOIN dbo.RoomSlots       AS rs ON rs.Id = r.RoomSlotId
                JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
                JOIN dbo.Hotels          AS h  ON h.Id  = cr.HotelId
                JOIN dbo.Sectors         AS s  ON s.Id  = r.SectorId
                JOIN dbo.Investors       AS i  ON i.Id  = r.InvestorId
                JOIN dbo.Presenters      AS p  ON p.Id  = r.PresenterId
                WHERE r.Status = N'Confirmed';
                """));

            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
                    @HotelId  INT = NULL,
                    @SectorId INT = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT
                        ReservationId, HotelId, HotelName, HotelCity, ConferenceRoomId, ConferenceRoomName,
                        StartTime, EndTime, SectorName,
                        InvestorName, InvestorMobile, PresenterName, PresenterMobile, Notes
                    FROM rpt.vw_MeetingSchedule
                    WHERE (@HotelId IS NULL OR HotelId = @HotelId)
                      AND (@SectorId IS NULL OR SectorId = @SectorId)
                    ORDER BY HotelName, ConferenceRoomName, StartTime
                    OPTION (RECOMPILE); -- optional filters: plan for the values actually passed
                END;
                """));

            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_HotelOptions
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT HotelId, HotelName
                    FROM (
                        SELECT CAST(NULL AS INT) AS HotelId, N'(All hotels)' AS HotelName, 0 AS SortGroup
                        UNION ALL
                        SELECT Id, Name, 1 FROM dbo.Hotels
                    ) AS options
                    ORDER BY SortGroup, HotelName;
                END;
                """));

            migrationBuilder.Sql(Module("""
                CREATE OR ALTER PROCEDURE rpt.usp_SectorOptions
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT SectorId, SectorName
                    FROM (
                        SELECT CAST(NULL AS INT) AS SectorId, N'(All sectors)' AS SectorName, 0 AS SortGroup
                        UNION ALL
                        SELECT Id, Name, 1 FROM dbo.Sectors
                    ) AS options
                    ORDER BY SortGroup, SectorName;
                END;
                """));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_SectorOptions;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_HotelOptions;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS rpt.usp_MeetingSchedule;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS rpt.vw_MeetingSchedule;");
            migrationBuilder.DropSchema("rpt");
        }

        /// <summary>
        /// Views and procedures must start their own batch. Wrapping them in EXEC keeps that true even when EF nests
        /// the statement inside an IF block, as it does in idempotent deployment scripts.
        /// </summary>
        private static string Module(string sql) => $"EXEC(N'{sql.Replace("'", "''", StringComparison.Ordinal)}');";
    }
}
