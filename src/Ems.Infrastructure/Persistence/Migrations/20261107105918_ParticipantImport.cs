using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ems.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The SSIS investor and presenter import. The package copies each CSV file as it is into etl.ParticipantStaging,
    /// then etl.usp_ImportParticipants checks every row against the same rules as the web app's forms and applies the
    /// good ones in one transaction. dbo.ETL_ImportLogs gains the record type and a detail column, which says what was
    /// added or why a row was rejected.
    /// </summary>
    public partial class ParticipantImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Detail",
                table: "ETL_ImportLogs",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.AddColumn<string>(
                name: "ParticipantNameInserted",
                table: "ETL_ImportLogs",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                collation: "Latin1_General_100_CI_AS");

            migrationBuilder.AddColumn<string>(
                name: "RecordType",
                table: "ETL_ImportLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Hotel");

            migrationBuilder.CreateIndex(
                name: "IX_ETL_ImportLogs_RecordType_ProcessedAt",
                table: "ETL_ImportLogs",
                columns: new[] { "RecordType", "ProcessedAt" },
                descending: new[] { false, true });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ETL_ImportLogs_RecordType",
                table: "ETL_ImportLogs",
                sql: "[RecordType] IN ('Hotel', 'Investor', 'Presenter', 'Participant')");

            migrationBuilder.EnsureSchema("etl");

            // Every value lands as text, exactly as the file had it, so a bad value never fails the load: the
            // procedure rejects it with a reason instead. The columns are wider than the real ones for the same reason.
            migrationBuilder.Sql("""
                CREATE TABLE etl.ParticipantStaging (
                    Id       INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_ParticipantStaging PRIMARY KEY,
                    FileName NVARCHAR(260) COLLATE Latin1_General_100_CI_AS NOT NULL,
                    [Role]   NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    Name     NVARCHAR(300) COLLATE Latin1_General_100_CI_AS NULL,
                    Mobile   NVARCHAR(60)  COLLATE Latin1_General_100_CI_AS NULL,
                    Email    NVARCHAR(400) COLLATE Latin1_General_100_CI_AS NULL,
                    Website  NVARCHAR(400) COLLATE Latin1_General_100_CI_AS NULL,
                    Sector   NVARCHAR(150) COLLATE Latin1_General_100_CI_AS NULL,
                    [Day]    NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    [From]   NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    [To]     NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL);
                CREATE INDEX IX_ParticipantStaging_FileName ON etl.ParticipantStaging (FileName);
                """);

            migrationBuilder.Sql(Module(ImportParticipantsProcedure));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS etl.usp_ImportParticipants;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS etl.ParticipantStaging;");
            migrationBuilder.Sql("IF SCHEMA_ID(N'etl') IS NOT NULL EXEC(N'DROP SCHEMA etl');");
            migrationBuilder.Sql("DELETE FROM dbo.ETL_ImportLogs WHERE RecordType <> N'Hotel';");

            migrationBuilder.DropIndex(
                name: "IX_ETL_ImportLogs_RecordType_ProcessedAt",
                table: "ETL_ImportLogs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ETL_ImportLogs_RecordType",
                table: "ETL_ImportLogs");

            migrationBuilder.DropColumn(
                name: "Detail",
                table: "ETL_ImportLogs");

            migrationBuilder.DropColumn(
                name: "ParticipantNameInserted",
                table: "ETL_ImportLogs");

            migrationBuilder.DropColumn(
                name: "RecordType",
                table: "ETL_ImportLogs");
        }
            /// <summary>
        /// Checks and applies one staged file. Rows are judged one by one, in file order, and the first rule a row breaks
        /// is the reason it's rejected. Good rows register the participant if they're new (with the contact details of
        /// their first good row) and add the hours, merging them with any hours already given for that sector on that
        /// day, just like saving the form does. Rows that add nothing new are skipped. Every row is logged.
        /// </summary>
        private const string ImportParticipantsProcedure = """
            CREATE OR ALTER PROCEDURE etl.usp_ImportParticipants
                @FileName NVARCHAR(260)
            AS
            BEGIN
                SET NOCOUNT ON;
                SET XACT_ABORT ON;

                DECLARE @ProcessedAt DATETIME2(3) = SYSUTCDATETIME();

                CREATE TABLE #Rows (
                    Id            INT NOT NULL PRIMARY KEY,
                    RecordType    NVARCHAR(20)  COLLATE Latin1_General_100_CI_AS NOT NULL,
                    Name          NVARCHAR(300) COLLATE Latin1_General_100_CI_AS NULL,
                    Mobile        NVARCHAR(60)  COLLATE Latin1_General_100_CI_AS NULL,
                    Email         NVARCHAR(400) COLLATE Latin1_General_100_CI_AS NULL,
                    Website       NVARCHAR(400) COLLATE Latin1_General_100_CI_AS NULL,
                    SectorText    NVARCHAR(150) COLLATE Latin1_General_100_CI_AS NULL,
                    SectorId      INT NULL,
                    SectorName    NVARCHAR(100) COLLATE Latin1_General_100_CI_AS NULL,
                    DayText       NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    [Day]         DATE NULL,
                    FromText      NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    ToText        NVARCHAR(40)  COLLATE Latin1_General_100_CI_AS NULL,
                    StartTime     TIME(0) NULL,
                    EndTime       TIME(0) NULL,
                    WebsiteOk     BIT NOT NULL DEFAULT 1,
                    Problem       NVARCHAR(400) COLLATE Latin1_General_100_CI_AS NULL,
                    ParticipantId INT NULL,
                    IsNew         BIT NOT NULL DEFAULT 0,
                    Status        NVARCHAR(20)  COLLATE Latin1_General_100_CI_AS NULL);

                -- 1. Tidy each value the way the forms do: trim it, treat blank as missing, and strip phone separators.
                INSERT INTO #Rows (Id, RecordType, Name, Mobile, Email, Website, SectorText, DayText, FromText, ToText)
                SELECT
                    s.Id,
                    CASE UPPER(LTRIM(RTRIM(s.[Role]))) WHEN N'INVESTOR' THEN N'Investor' WHEN N'PRESENTER' THEN N'Presenter' ELSE N'Participant' END,
                    NULLIF(LTRIM(RTRIM(s.Name)), N''),
                    NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(s.Mobile)), N' ', N''), NCHAR(9), N''), N'-', N''), N'.', N''), N'(', N''), N')', N''), N''),
                    NULLIF(LTRIM(RTRIM(s.Email)), N''),
                    NULLIF(LTRIM(RTRIM(s.Website)), N''),
                    NULLIF(LTRIM(RTRIM(s.Sector)), N''),
                    NULLIF(LTRIM(RTRIM(s.[Day])), N''),
                    NULLIF(LTRIM(RTRIM(s.[From])), N''),
                    NULLIF(LTRIM(RTRIM(s.[To])), N'')
                FROM etl.ParticipantStaging AS s
                WHERE s.FileName = @FileName;

                -- 2. Read what the text means: the sector, the day (yyyy-mm-dd) and the times (13:00 or 1:00 PM).
                UPDATE r SET
                    SectorId   = sector.Id,
                    SectorName = sector.Name,
                    [Day]      = TRY_CONVERT(DATE, r.DayText, 23),
                    StartTime  = TRY_CONVERT(TIME(0), r.FromText),
                    EndTime    = TRY_CONVERT(TIME(0), r.ToText)
                FROM #Rows AS r
                OUTER APPLY (SELECT TOP (1) x.Id, x.Name FROM dbo.Sectors AS x WHERE x.Name = r.SectorText) AS sector;

                -- 3. A website is a public http(s) address on a domain name. A bare domain gets https:// and a trailing
                --    slash, any query or fragment is dropped, and the host is lower-cased, as the web app stores it.
                UPDATE r SET
                    Website = CASE WHEN web.Ok = 1 THEN f.Tidy END,
                    WebsiteOk = web.Ok
                FROM #Rows AS r
                CROSS APPLY (SELECT CASE WHEN r.Website LIKE N'%://%' THEN r.Website ELSE N'https://' + r.Website END AS Address) AS a
                CROSS APPLY (SELECT LOWER(LEFT(a.Address, CHARINDEX(N'://', a.Address) - 1)) AS Scheme, SUBSTRING(a.Address, CHARINDEX(N'://', a.Address) + 3, 400) AS Rest) AS b
                CROSS APPLY (SELECT PATINDEX(N'%[/?#]%', b.Rest) AS Cut) AS c
                CROSS APPLY (SELECT CASE WHEN c.Cut = 0 THEN b.Rest ELSE LEFT(b.Rest, c.Cut - 1) END AS Host,
                                    CASE WHEN c.Cut = 0 THEN N'' ELSE SUBSTRING(b.Rest, c.Cut, 400) END AS Tail) AS d
                CROSS APPLY (SELECT CASE WHEN PATINDEX(N'%[?#]%', d.Tail) = 0 THEN d.Tail ELSE LEFT(d.Tail, PATINDEX(N'%[?#]%', d.Tail) - 1) END AS Path) AS e
                CROSS APPLY (SELECT b.Scheme + N'://' + LOWER(d.Host) + CASE WHEN e.Path = N'' THEN N'/' ELSE e.Path END AS Tidy) AS f
                CROSS APPLY (SELECT CASE
                    WHEN b.Scheme NOT IN (N'http', N'https') THEN 0
                    WHEN d.Host COLLATE Latin1_General_BIN2 LIKE N'%[^a-zA-Z0-9.-]%' THEN 0
                    WHEN d.Host NOT LIKE N'%_._%' OR d.Host LIKE N'.%' OR d.Host LIKE N'%.' OR d.Host LIKE N'-%' OR d.Host LIKE N'%..%' THEN 0
                    WHEN d.Host COLLATE Latin1_General_BIN2 NOT LIKE N'%[^0-9.]%' THEN 0
                    WHEN d.Host LIKE N'%.local' OR d.Host LIKE N'%.localhost' OR d.Host LIKE N'%.internal' OR d.Host LIKE N'%.home.arpa' THEN 0
                    WHEN e.Path LIKE N'% %' OR LEN(f.Tidy) > 300 THEN 0
                    ELSE 1 END AS Ok) AS web
                WHERE r.Website IS NOT NULL;

                -- 4. The first rule a row breaks is why it's rejected.
                UPDATE #Rows SET Problem = CASE
                    WHEN RecordType = N'Participant' THEN N'The role must be Investor or Presenter.'
                    WHEN Name IS NULL THEN N'The name is missing.'
                    WHEN LEN(Name) > 150 THEN N'The name is longer than 150 characters.'
                    WHEN Mobile IS NULL THEN N'The mobile number is missing.'
                    WHEN LEN(CASE WHEN LEFT(Mobile, 1) = N'+' THEN SUBSTRING(Mobile, 2, 60) ELSE Mobile END) NOT BETWEEN 7 AND 15
                      OR (CASE WHEN LEFT(Mobile, 1) = N'+' THEN SUBSTRING(Mobile, 2, 60) ELSE Mobile END) COLLATE Latin1_General_BIN2 LIKE N'%[^0-9]%'
                        THEN N'The mobile number should have 7 to 15 digits, optionally starting with +.'
                    WHEN Email IS NOT NULL AND (LEN(Email) > 254 OR Email NOT LIKE N'_%@%_' OR Email LIKE N'%@%@%')
                        THEN N'The email address isn''t valid.'
                    WHEN WebsiteOk = 0 THEN N'The website isn''t a public web address, like efgholding.com.'
                    WHEN SectorText IS NULL THEN N'The sector is missing.'
                    WHEN SectorId IS NULL THEN LEFT(N'There''s no sector called ' + SectorText + N'.', 400)
                    WHEN DayText IS NULL THEN N'The day is missing.'
                    WHEN [Day] IS NULL THEN N'The day must be a date like 2026-11-08.'
                    WHEN FromText IS NULL OR ToText IS NULL THEN N'Both From and To are needed.'
                    WHEN StartTime IS NULL OR EndTime IS NULL THEN N'From and To must be times like 13:00 or 1:00 PM.'
                    WHEN DATEPART(SECOND, StartTime) <> 0 OR DATEPART(SECOND, EndTime) <> 0 THEN N'Times must be whole minutes.'
                    WHEN EndTime <= StartTime THEN N'To must be later than From.'
                    WHEN DATEDIFF(MINUTE, StartTime, EndTime) < 60 THEN N'The hours are shorter than a one-hour meeting.'
                END;

                BEGIN TRANSACTION;

                -- 5. Who each good row is about. Names are unique within a role, whatever their case.
                UPDATE r SET ParticipantId = i.Id FROM #Rows AS r JOIN dbo.Investors AS i WITH (UPDLOCK, HOLDLOCK) ON i.Name = r.Name
                WHERE r.Problem IS NULL AND r.RecordType = N'Investor';
                UPDATE r SET ParticipantId = p.Id FROM #Rows AS r JOIN dbo.Presenters AS p WITH (UPDLOCK, HOLDLOCK) ON p.Name = r.Name
                WHERE r.Problem IS NULL AND r.RecordType = N'Presenter';
                UPDATE #Rows SET IsNew = 1 WHERE Problem IS NULL AND ParticipantId IS NULL;

                -- New participants get the contact details of their first good row.
                INSERT INTO dbo.Investors (Name, Mobile, Email, Website, ConcurrencyStamp)
                SELECT Name, Mobile, Email, Website, NEWID()
                FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY r.Name ORDER BY r.Id) AS Position FROM #Rows AS r WHERE r.IsNew = 1 AND r.RecordType = N'Investor') AS firsts
                WHERE Position = 1;
                INSERT INTO dbo.Presenters (Name, Mobile, Email, Website, ConcurrencyStamp)
                SELECT Name, Mobile, Email, Website, NEWID()
                FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY r.Name ORDER BY r.Id) AS Position FROM #Rows AS r WHERE r.IsNew = 1 AND r.RecordType = N'Presenter') AS firsts
                WHERE Position = 1;

                UPDATE r SET ParticipantId = i.Id FROM #Rows AS r JOIN dbo.Investors AS i ON i.Name = r.Name WHERE r.IsNew = 1 AND r.RecordType = N'Investor';
                UPDATE r SET ParticipantId = p.Id FROM #Rows AS r JOIN dbo.Presenters AS p ON p.Name = r.Name WHERE r.IsNew = 1 AND r.RecordType = N'Presenter';

                -- 6. Hours they already have, or that an earlier row of this file already gave, add nothing.
                SELECT N'Investor' COLLATE Latin1_General_100_CI_AS AS RecordType, a.InvestorId AS ParticipantId, a.SectorId, a.[Date] AS [Day], a.StartTime, a.EndTime
                INTO #Existing
                FROM dbo.InvestorAvailability AS a WHERE a.InvestorId IN (SELECT ParticipantId FROM #Rows WHERE RecordType = N'Investor')
                UNION ALL
                SELECT N'Presenter', a.PresenterId, a.SectorId, a.[Date], a.StartTime, a.EndTime
                FROM dbo.PresenterAvailability AS a WHERE a.PresenterId IN (SELECT ParticipantId FROM #Rows WHERE RecordType = N'Presenter');

                UPDATE r SET Status = CASE
                    WHEN r.Problem IS NOT NULL THEN N'Rejected'
                    WHEN EXISTS (SELECT 1 FROM #Existing AS x
                                 WHERE x.RecordType = r.RecordType AND x.ParticipantId = r.ParticipantId AND x.SectorId = r.SectorId AND x.[Day] = r.[Day]
                                   AND x.StartTime <= r.StartTime AND r.EndTime <= x.EndTime) THEN N'Skipped'
                    WHEN EXISTS (SELECT 1 FROM #Rows AS earlier
                                 WHERE earlier.Id < r.Id AND earlier.Problem IS NULL AND earlier.RecordType = r.RecordType AND earlier.ParticipantId = r.ParticipantId
                                   AND earlier.SectorId = r.SectorId AND earlier.[Day] = r.[Day]
                                   AND earlier.StartTime <= r.StartTime AND r.EndTime <= earlier.EndTime) THEN N'Skipped'
                    ELSE N'Inserted' END
                FROM #Rows AS r;

                -- 7. Merge the new hours with what's there, sector by sector and day by day, so overlapping or touching
                --    hours become one stretch, the way saving the form does.
                SELECT x.RecordType, x.ParticipantId, x.SectorId, x.[Day], x.StartTime, x.EndTime
                INTO #Windows
                FROM #Existing AS x
                WHERE EXISTS (SELECT 1 FROM #Rows AS r WHERE r.Status = N'Inserted' AND r.RecordType = x.RecordType AND r.ParticipantId = x.ParticipantId
                                AND r.SectorId = x.SectorId AND r.[Day] = x.[Day])
                UNION ALL
                SELECT r.RecordType, r.ParticipantId, r.SectorId, r.[Day], r.StartTime, r.EndTime FROM #Rows AS r WHERE r.Status = N'Inserted';

                WITH ordered AS (
                    SELECT w.*, MAX(w.EndTime) OVER (PARTITION BY w.RecordType, w.ParticipantId, w.SectorId, w.[Day]
                                                     ORDER BY w.StartTime, w.EndTime ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) AS ReachBefore
                    FROM #Windows AS w),
                islands AS (
                    SELECT o.*, SUM(CASE WHEN o.ReachBefore IS NULL OR o.StartTime > o.ReachBefore THEN 1 ELSE 0 END)
                                OVER (PARTITION BY o.RecordType, o.ParticipantId, o.SectorId, o.[Day] ORDER BY o.StartTime, o.EndTime ROWS UNBOUNDED PRECEDING) AS Island
                    FROM ordered AS o)
                SELECT RecordType, ParticipantId, SectorId, [Day], MIN(StartTime) AS StartTime, MAX(EndTime) AS EndTime
                INTO #Merged
                FROM islands
                GROUP BY RecordType, ParticipantId, SectorId, [Day], Island;

                DELETE a FROM dbo.InvestorAvailability AS a
                WHERE EXISTS (SELECT 1 FROM #Merged AS m WHERE m.RecordType = N'Investor' AND m.ParticipantId = a.InvestorId AND m.SectorId = a.SectorId AND m.[Day] = a.[Date]);
                INSERT INTO dbo.InvestorAvailability (InvestorId, SectorId, [Date], StartTime, EndTime)
                SELECT ParticipantId, SectorId, [Day], StartTime, EndTime FROM #Merged WHERE RecordType = N'Investor';

                DELETE a FROM dbo.PresenterAvailability AS a
                WHERE EXISTS (SELECT 1 FROM #Merged AS m WHERE m.RecordType = N'Presenter' AND m.ParticipantId = a.PresenterId AND m.SectorId = a.SectorId AND m.[Day] = a.[Date]);
                INSERT INTO dbo.PresenterAvailability (PresenterId, SectorId, [Date], StartTime, EndTime)
                SELECT ParticipantId, SectorId, [Day], StartTime, EndTime FROM #Merged WHERE RecordType = N'Presenter';

                -- Anyone whose hours changed gets a new concurrency stamp, so a form opened before the import can't
                -- quietly save over it.
                UPDATE i SET ConcurrencyStamp = NEWID() FROM dbo.Investors AS i
                WHERE i.Id IN (SELECT ParticipantId FROM #Rows WHERE Status = N'Inserted' AND RecordType = N'Investor' AND IsNew = 0);
                UPDATE p SET ConcurrencyStamp = NEWID() FROM dbo.Presenters AS p
                WHERE p.Id IN (SELECT ParticipantId FROM #Rows WHERE Status = N'Inserted' AND RecordType = N'Presenter' AND IsNew = 0);

                -- 8. One log row per file row, in file order: what was added, or why not.
                INSERT INTO dbo.ETL_ImportLogs (FileName, HotelNameInserted, ParticipantNameInserted, RecordType, Detail, ProcessedAt, Status)
                SELECT
                    @FileName,
                    NULL,
                    LEFT(r.Name, 150),
                    r.RecordType,
                    LEFT(CASE
                        WHEN r.Status = N'Rejected' THEN r.Problem
                        ELSE CASE WHEN r.Status = N'Skipped' THEN N'Already has ' WHEN r.IsNew = 1 THEN N'New, with ' ELSE N'Added ' END
                             + r.SectorName + N' on ' + FORMAT(r.[Day], N'ddd d MMM', N'en-US') + N', '
                             + FORMAT(CAST(r.StartTime AS DATETIME2(0)), N'h:mm tt', N'en-US') + N' – '
                             + FORMAT(CAST(r.EndTime AS DATETIME2(0)), N'h:mm tt', N'en-US')
                    END, 400),
                    @ProcessedAt,
                    r.Status
                FROM #Rows AS r
                ORDER BY r.Id;

                DELETE FROM etl.ParticipantStaging WHERE FileName = @FileName;

                COMMIT TRANSACTION;
            END;
            """;

        /// <summary>
        /// SQL Server wants each procedure in a batch of its own. Wrapping it in EXEC keeps that true even when EF puts
        /// the statement inside an IF block, which it does in idempotent deployment scripts.
        /// </summary>
        private static string Module(string sql) => $"EXEC(N'{sql.Replace("'", "''", StringComparison.Ordinal)}');";
    }
}
