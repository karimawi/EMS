IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [Hotels] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [City] nvarchar(80) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Address] nvarchar(250) COLLATE Latin1_General_100_CI_AS NULL,
        [Phone] varchar(20) COLLATE Latin1_General_100_CI_AS NULL,
        [Email] nvarchar(254) COLLATE Latin1_General_100_CI_AS NULL,
        [StarRating] int NULL,
        CONSTRAINT [PK_Hotels] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Hotels_StarRating] CHECK ([StarRating] BETWEEN 1 AND 5)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [Investors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Mobile] varchar(20) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Email] nvarchar(254) COLLATE Latin1_General_100_CI_AS NULL,
        [ConcurrencyStamp] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Investors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [Presenters] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Mobile] varchar(20) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Email] nvarchar(254) COLLATE Latin1_General_100_CI_AS NULL,
        [ConcurrencyStamp] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Presenters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [Sectors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(60) COLLATE Latin1_General_100_CI_AS NOT NULL,
        CONSTRAINT [PK_Sectors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [ConferenceRooms] (
        [Id] int NOT NULL IDENTITY,
        [HotelId] int NOT NULL,
        [Name] nvarchar(100) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [Capacity] int NOT NULL,
        CONSTRAINT [PK_ConferenceRooms] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ConferenceRooms_Capacity] CHECK ([Capacity] BETWEEN 2 AND 2000),
        CONSTRAINT [FK_ConferenceRooms_Hotels_HotelId] FOREIGN KEY ([HotelId]) REFERENCES [Hotels] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [InvestorAvailability] (
        [Id] int NOT NULL IDENTITY,
        [SectorId] int NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        [InvestorId] int NOT NULL,
        CONSTRAINT [PK_InvestorAvailability] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InvestorAvailability_TimeRange] CHECK ([StartTime] < [EndTime]),
        CONSTRAINT [FK_InvestorAvailability_Investors_InvestorId] FOREIGN KEY ([InvestorId]) REFERENCES [Investors] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InvestorAvailability_Sectors_SectorId] FOREIGN KEY ([SectorId]) REFERENCES [Sectors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [PresenterAvailability] (
        [Id] int NOT NULL IDENTITY,
        [SectorId] int NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        [PresenterId] int NOT NULL,
        CONSTRAINT [PK_PresenterAvailability] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PresenterAvailability_TimeRange] CHECK ([StartTime] < [EndTime]),
        CONSTRAINT [FK_PresenterAvailability_Presenters_PresenterId] FOREIGN KEY ([PresenterId]) REFERENCES [Presenters] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PresenterAvailability_Sectors_SectorId] FOREIGN KEY ([SectorId]) REFERENCES [Sectors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [RoomSlots] (
        [Id] int NOT NULL IDENTITY,
        [ConferenceRoomId] int NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        CONSTRAINT [PK_RoomSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RoomSlots_TimeRange] CHECK ([StartTime] < [EndTime]),
        CONSTRAINT [FK_RoomSlots_ConferenceRooms_ConferenceRoomId] FOREIGN KEY ([ConferenceRoomId]) REFERENCES [ConferenceRooms] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE TABLE [Reservations] (
        [Id] int NOT NULL IDENTITY,
        [InvestorId] int NOT NULL,
        [PresenterId] int NOT NULL,
        [RoomSlotId] int NOT NULL,
        [SectorId] int NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [Notes] nvarchar(500) COLLATE Latin1_General_100_CI_AS NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL,
        [CancelledAtUtc] datetime2(3) NULL,
        [CancellationReason] nvarchar(250) COLLATE Latin1_General_100_CI_AS NULL,
        CONSTRAINT [PK_Reservations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reservations_Status] CHECK ([Status] IN ('Confirmed', 'Cancelled')),
        CONSTRAINT [FK_Reservations_Investors_InvestorId] FOREIGN KEY ([InvestorId]) REFERENCES [Investors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Presenters_PresenterId] FOREIGN KEY ([PresenterId]) REFERENCES [Presenters] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_RoomSlots_RoomSlotId] FOREIGN KEY ([RoomSlotId]) REFERENCES [RoomSlots] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reservations_Sectors_SectorId] FOREIGN KEY ([SectorId]) REFERENCES [Sectors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Sectors]'))
        SET IDENTITY_INSERT [Sectors] ON;
    EXEC(N'INSERT INTO [Sectors] ([Id], [Name])
    VALUES (1, N''Agriculture''),
    (2, N''Education''),
    (3, N''Energy''),
    (4, N''Finance''),
    (5, N''FinTech''),
    (6, N''Healthcare''),
    (7, N''IT''),
    (8, N''Logistics''),
    (9, N''Manufacturing''),
    (10, N''Real Estate''),
    (11, N''Restaurants''),
    (12, N''Retail''),
    (13, N''Telecom''),
    (14, N''Tourism'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Sectors]'))
        SET IDENTITY_INSERT [Sectors] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ConferenceRooms_HotelId_Name] ON [ConferenceRooms] ([HotelId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Hotels_Name] ON [Hotels] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_InvestorAvailability_InvestorId] ON [InvestorAvailability] ([InvestorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_InvestorAvailability_SectorId] ON [InvestorAvailability] ([SectorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Investors_Name] ON [Investors] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_PresenterAvailability_PresenterId] ON [PresenterAvailability] ([PresenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_PresenterAvailability_SectorId] ON [PresenterAvailability] ([SectorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Presenters_Name] ON [Presenters] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Reservations_InvestorId_Status] ON [Reservations] ([InvestorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Reservations_PresenterId_Status] ON [Reservations] ([PresenterId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Reservations_SectorId] ON [Reservations] ([SectorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Reservations_ConfirmedSlot] ON [Reservations] ([RoomSlotId]) WHERE [Status] = ''Confirmed''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RoomSlots_ConferenceRoomId_StartTime] ON [RoomSlots] ([ConferenceRoomId], [StartTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Sectors_Name] ON [Sectors] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112630_InitialSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261105112630_InitialSchema', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    IF SCHEMA_ID(N'rpt') IS NULL EXEC(N'CREATE SCHEMA [rpt];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    EXEC(N'CREATE OR ALTER VIEW rpt.vw_MeetingSchedule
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
    WHERE r.Status = N''Confirmed'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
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
        OPTION (RECOMPILE); -- both filters are optional, so plan for the values we actually got
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_HotelOptions
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT HotelId, HotelName
        FROM (
            SELECT CAST(NULL AS INT) AS HotelId, N''(All hotels)'' AS HotelName, 0 AS SortGroup
            UNION ALL
            SELECT Id, Name, 1 FROM dbo.Hotels
        ) AS options
        ORDER BY SortGroup, HotelName;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_SectorOptions
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT SectorId, SectorName
        FROM (
            SELECT CAST(NULL AS INT) AS SectorId, N''(All sectors)'' AS SectorName, 0 AS SortGroup
            UNION ALL
            SELECT Id, Name, 1 FROM dbo.Sectors
        ) AS options
        ORDER BY SortGroup, SectorName;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105112707_ReportingObjects'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261105112707_ReportingObjects', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Presenters] ADD [CustomIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Presenters] ADD [DetectedIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Presenters] ADD [Website] nvarchar(300) COLLATE Latin1_General_100_CI_AS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Investors] ADD [CustomIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Investors] ADD [DetectedIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Investors] ADD [Website] nvarchar(300) COLLATE Latin1_General_100_CI_AS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    CREATE TABLE [CompanyIcons] (
        [Id] uniqueidentifier NOT NULL,
        [Content] varbinary(max) NOT NULL,
        [ContentType] varchar(32) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [SourceUrl] nvarchar(2048) COLLATE Latin1_General_100_CI_AS NULL,
        [CreatedAtUtc] datetime2(3) NOT NULL,
        CONSTRAINT [PK_CompanyIcons] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Presenters_CustomIconId] ON [Presenters] ([CustomIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Presenters_DetectedIconId] ON [Presenters] ([DetectedIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Investors_CustomIconId] ON [Investors] ([CustomIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Investors_DetectedIconId] ON [Investors] ([DetectedIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Investors] ADD CONSTRAINT [FK_Investors_CompanyIcons_CustomIconId] FOREIGN KEY ([CustomIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Investors] ADD CONSTRAINT [FK_Investors_CompanyIcons_DetectedIconId] FOREIGN KEY ([DetectedIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Presenters] ADD CONSTRAINT [FK_Presenters_CompanyIcons_CustomIconId] FOREIGN KEY ([CustomIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Presenters] ADD CONSTRAINT [FK_Presenters_CompanyIcons_DetectedIconId] FOREIGN KEY ([DetectedIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106112056_ParticipantWebsitesAndIcons'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106112056_ParticipantWebsitesAndIcons', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Hotels] ADD [CustomIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Hotels] ADD [DetectedIconId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Hotels] ADD [Website] nvarchar(300) COLLATE Latin1_General_100_CI_AS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Hotels_CustomIconId] ON [Hotels] ([CustomIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    CREATE INDEX [IX_Hotels_DetectedIconId] ON [Hotels] ([DetectedIconId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Hotels] ADD CONSTRAINT [FK_Hotels_CompanyIcons_CustomIconId] FOREIGN KEY ([CustomIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    ALTER TABLE [Hotels] ADD CONSTRAINT [FK_Hotels_CompanyIcons_DetectedIconId] FOREIGN KEY ([DetectedIconId]) REFERENCES [CompanyIcons] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106143829_HotelWebsitesAndIcons'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106143829_HotelWebsitesAndIcons', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    ALTER TABLE [Sectors] ADD [Icon] nvarchar(32) NOT NULL DEFAULT N'General';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Agriculture''
    WHERE [Id] = 1;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Education''
    WHERE [Id] = 2;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Energy''
    WHERE [Id] = 3;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Finance''
    WHERE [Id] = 4;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''FinTech''
    WHERE [Id] = 5;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Healthcare''
    WHERE [Id] = 6;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Technology''
    WHERE [Id] = 7;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Logistics''
    WHERE [Id] = 8;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Manufacturing''
    WHERE [Id] = 9;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''RealEstate''
    WHERE [Id] = 10;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Restaurants''
    WHERE [Id] = 11;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Retail''
    WHERE [Id] = 12;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Telecom''
    WHERE [Id] = 13;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    EXEC(N'UPDATE [Sectors] SET [Icon] = N''Tourism''
    WHERE [Id] = 14;
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106145519_SectorIcons'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106145519_SectorIcons', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    ALTER TABLE [Reservations] ADD [Outcome] nvarchar(16) NOT NULL DEFAULT N'Scheduled';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    ALTER TABLE [Reservations] ADD [OutcomeRecordedAtUtc] datetime2(3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'ALTER TABLE [Reservations] ADD CONSTRAINT [CK_Reservations_CancelledOutcome] CHECK ([Status] = ''Confirmed'' OR [Outcome] = ''Scheduled'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'ALTER TABLE [Reservations] ADD CONSTRAINT [CK_Reservations_Outcome] CHECK ([Outcome] IN (''Scheduled'', ''CheckedIn'', ''DealInterest'', ''FollowUp'', ''NoMatch''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'CREATE OR ALTER VIEW rpt.vw_MeetingSchedule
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
        r.CreatedAtUtc,
        r.Outcome,
        CASE r.Outcome
            WHEN N''CheckedIn''    THEN N''Checked in''
            WHEN N''DealInterest'' THEN N''Deal interest''
            WHEN N''FollowUp''     THEN N''Follow-up requested''
            WHEN N''NoMatch''      THEN N''No match''
            ELSE N''Scheduled''
        END AS OutcomeLabel
    FROM dbo.Reservations    AS r
    JOIN dbo.RoomSlots       AS rs ON rs.Id = r.RoomSlotId
    JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
    JOIN dbo.Hotels          AS h  ON h.Id  = cr.HotelId
    JOIN dbo.Sectors         AS s  ON s.Id  = r.SectorId
    JOIN dbo.Investors       AS i  ON i.Id  = r.InvestorId
    JOIN dbo.Presenters      AS p  ON p.Id  = r.PresenterId
    WHERE r.Status = N''Confirmed'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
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
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_EventKpis
        @HotelId INT = NULL
    AS
    BEGIN
        SET NOCOUNT ON;

        WITH slots AS (
            SELECT
                DATEDIFF(MINUTE, rs.StartTime, rs.EndTime) / 60.0 AS RoomHours,
                CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.Reservations AS r WHERE r.RoomSlotId = rs.Id AND r.Status = N''Confirmed''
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
                ISNULL(SUM(CASE WHEN Outcome <> N''Scheduled'' THEN 1 ELSE 0 END), 0) AS Held,
                ISNULL(SUM(CASE WHEN Outcome = N''DealInterest'' THEN 1 ELSE 0 END), 0) AS DealInterest,
                ISNULL(SUM(CASE WHEN Outcome = N''FollowUp'' THEN 1 ELSE 0 END), 0) AS FollowUps,
                ISNULL(SUM(CASE WHEN Outcome = N''NoMatch'' THEN 1 ELSE 0 END), 0) AS NoMatch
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
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_SectorInterest
        @HotelId INT = NULL
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT
            SectorId,
            SectorName,
            COUNT(*) AS Meetings,
            SUM(CASE WHEN Outcome <> N''Scheduled'' THEN 1 ELSE 0 END)    AS Held,
            SUM(CASE WHEN Outcome = N''DealInterest'' THEN 1 ELSE 0 END)  AS DealInterest,
            SUM(CASE WHEN Outcome = N''FollowUp'' THEN 1 ELSE 0 END)      AS FollowUps,
            SUM(CASE WHEN Outcome = N''NoMatch'' THEN 1 ELSE 0 END)       AS NoMatch,
            CAST(
                SUM(CASE WHEN Outcome IN (N''DealInterest'', N''FollowUp'') THEN 1.0 ELSE 0 END)
                / NULLIF(SUM(CASE WHEN Outcome IN (N''DealInterest'', N''FollowUp'', N''NoMatch'') THEN 1 ELSE 0 END), 0)
                AS DECIMAL(5, 4)) AS InterestRate
        FROM rpt.vw_MeetingSchedule
        WHERE @HotelId IS NULL OR HotelId = @HotelId
        GROUP BY SectorId, SectorName
        ORDER BY DealInterest DESC, FollowUps DESC, Meetings DESC, SectorName
        OPTION (RECOMPILE);
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107010120_MeetingOutcomes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107010120_MeetingOutcomes', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107011912_EtlImportLogs'
)
BEGIN
    CREATE TABLE [ETL_ImportLogs] (
        [Id] int NOT NULL IDENTITY,
        [FileName] nvarchar(260) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [HotelNameInserted] nvarchar(150) COLLATE Latin1_General_100_CI_AS NULL,
        [ProcessedAt] datetime2(3) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_ETL_ImportLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ETL_ImportLogs_Status] CHECK ([Status] IN ('Inserted', 'Skipped', 'Rejected'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107011912_EtlImportLogs'
)
BEGIN
    CREATE INDEX [IX_ETL_ImportLogs_ProcessedAt] ON [ETL_ImportLogs] ([ProcessedAt] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107011912_EtlImportLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107011912_EtlImportLogs', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    DROP INDEX [IX_RoomSlots_ConferenceRoomId_StartTime] ON [RoomSlots];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    ALTER TABLE [RoomSlots] ADD [Date] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'UPDATE dbo.[RoomSlots] SET [Date] = CONVERT(date, SYSDATETIME()) WHERE [Date] IS NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[RoomSlots]') AND [c].[name] = N'Date');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [RoomSlots] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [RoomSlots] ALTER COLUMN [Date] date NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    ALTER TABLE [InvestorAvailability] ADD [Date] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'UPDATE dbo.[InvestorAvailability] SET [Date] = CONVERT(date, SYSDATETIME()) WHERE [Date] IS NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[InvestorAvailability]') AND [c].[name] = N'Date');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [InvestorAvailability] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [InvestorAvailability] ALTER COLUMN [Date] date NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    ALTER TABLE [PresenterAvailability] ADD [Date] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'UPDATE dbo.[PresenterAvailability] SET [Date] = CONVERT(date, SYSDATETIME()) WHERE [Date] IS NULL;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PresenterAvailability]') AND [c].[name] = N'Date');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [PresenterAvailability] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [PresenterAvailability] ALTER COLUMN [Date] date NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RoomSlots_ConferenceRoomId_Date_StartTime] ON [RoomSlots] ([ConferenceRoomId], [Date], [StartTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    CREATE INDEX [IX_RoomSlots_Date_StartTime] ON [RoomSlots] ([Date], [StartTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'CREATE OR ALTER VIEW rpt.vw_MeetingSchedule
    AS
    SELECT
        r.Id         AS ReservationId,
        h.Id         AS HotelId,
        h.Name       AS HotelName,
        h.City       AS HotelCity,
        cr.Id        AS ConferenceRoomId,
        cr.Name      AS ConferenceRoomName,
        rs.[Date]    AS MeetingDate,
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
            WHEN N''CheckedIn''    THEN N''Checked in''
            WHEN N''DealInterest'' THEN N''Deal interest''
            WHEN N''FollowUp''     THEN N''Follow-up requested''
            WHEN N''NoMatch''      THEN N''No match''
            ELSE N''Scheduled''
        END AS OutcomeLabel
    FROM dbo.Reservations    AS r
    JOIN dbo.RoomSlots       AS rs ON rs.Id = r.RoomSlotId
    JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
    JOIN dbo.Hotels          AS h  ON h.Id  = cr.HotelId
    JOIN dbo.Sectors         AS s  ON s.Id  = r.SectorId
    JOIN dbo.Investors       AS i  ON i.Id  = r.InvestorId
    JOIN dbo.Presenters      AS p  ON p.Id  = r.PresenterId
    WHERE r.Status = N''Confirmed'';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_MeetingSchedule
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
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_EventKpis
        @HotelId INT = NULL,
        @MeetingDate DATE = NULL
    AS
    BEGIN
        SET NOCOUNT ON;

        WITH slots AS (
            SELECT
                DATEDIFF(MINUTE, rs.StartTime, rs.EndTime) / 60.0 AS RoomHours,
                CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.Reservations AS r WHERE r.RoomSlotId = rs.Id AND r.Status = N''Confirmed''
                ) THEN 1 ELSE 0 END AS IsBooked
            FROM dbo.RoomSlots       AS rs
            JOIN dbo.ConferenceRooms AS cr ON cr.Id = rs.ConferenceRoomId
            WHERE (@HotelId IS NULL OR cr.HotelId = @HotelId)
              AND (@MeetingDate IS NULL OR rs.[Date] = @MeetingDate)
        ),
        hours AS (
            SELECT ISNULL(SUM(RoomHours), 0) AS Total, ISNULL(SUM(RoomHours * IsBooked), 0) AS Booked FROM slots
        ),
        meetings AS (
            SELECT
                COUNT(*) AS Meetings,
                ISNULL(SUM(CASE WHEN Outcome <> N''Scheduled'' THEN 1 ELSE 0 END), 0) AS Held,
                ISNULL(SUM(CASE WHEN Outcome = N''DealInterest'' THEN 1 ELSE 0 END), 0) AS DealInterest,
                ISNULL(SUM(CASE WHEN Outcome = N''FollowUp'' THEN 1 ELSE 0 END), 0) AS FollowUps,
                ISNULL(SUM(CASE WHEN Outcome = N''NoMatch'' THEN 1 ELSE 0 END), 0) AS NoMatch
            FROM rpt.vw_MeetingSchedule
            WHERE (@HotelId IS NULL OR HotelId = @HotelId)
          AND (@MeetingDate IS NULL OR MeetingDate = @MeetingDate)
        )
        SELECT
            CAST(hours.Total AS DECIMAL(9, 1))  AS TotalRoomHours,
            CAST(hours.Booked AS DECIMAL(9, 1)) AS BookedRoomHours,
            CAST(ISNULL(hours.Booked / NULLIF(hours.Total, 0), 0) AS DECIMAL(5, 4)) AS RoomUtilization,
            meetings.Meetings, meetings.Held, meetings.DealInterest, meetings.FollowUps, meetings.NoMatch
        FROM hours CROSS JOIN meetings
        OPTION (RECOMPILE);
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_SectorInterest
        @HotelId INT = NULL,
        @MeetingDate DATE = NULL
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT
            SectorId,
            SectorName,
            COUNT(*) AS Meetings,
            SUM(CASE WHEN Outcome <> N''Scheduled'' THEN 1 ELSE 0 END)    AS Held,
            SUM(CASE WHEN Outcome = N''DealInterest'' THEN 1 ELSE 0 END)  AS DealInterest,
            SUM(CASE WHEN Outcome = N''FollowUp'' THEN 1 ELSE 0 END)      AS FollowUps,
            SUM(CASE WHEN Outcome = N''NoMatch'' THEN 1 ELSE 0 END)       AS NoMatch,
            CAST(
                SUM(CASE WHEN Outcome IN (N''DealInterest'', N''FollowUp'') THEN 1.0 ELSE 0 END)
                / NULLIF(SUM(CASE WHEN Outcome IN (N''DealInterest'', N''FollowUp'', N''NoMatch'') THEN 1 ELSE 0 END), 0)
                AS DECIMAL(5, 4)) AS InterestRate
        FROM rpt.vw_MeetingSchedule
        WHERE (@HotelId IS NULL OR HotelId = @HotelId)
      AND (@MeetingDate IS NULL OR MeetingDate = @MeetingDate)
        GROUP BY SectorId, SectorName
        ORDER BY DealInterest DESC, FollowUps DESC, Meetings DESC, SectorName
        OPTION (RECOMPILE);
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE rpt.usp_DayOptions
    AS
    BEGIN
        SET NOCOUNT ON;

        SELECT MeetingDate, DayLabel
        FROM (
            SELECT CAST(NULL AS DATE) AS MeetingDate, N''(All days)'' AS DayLabel, 0 AS SortGroup
            UNION ALL
            SELECT days.[Date], FORMAT(days.[Date], N''dddd d MMMM yyyy'', N''en-US''), 1
            FROM (SELECT DISTINCT [Date] FROM dbo.RoomSlots) AS days
        ) AS options
        ORDER BY SortGroup, MeetingDate;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107102743_EventDays'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107102743_EventDays', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    ALTER TABLE [ETL_ImportLogs] ADD [Detail] nvarchar(400) COLLATE Latin1_General_100_CI_AS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    ALTER TABLE [ETL_ImportLogs] ADD [ParticipantNameInserted] nvarchar(150) COLLATE Latin1_General_100_CI_AS NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    ALTER TABLE [ETL_ImportLogs] ADD [RecordType] nvarchar(20) NOT NULL DEFAULT N'Hotel';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    CREATE INDEX [IX_ETL_ImportLogs_RecordType_ProcessedAt] ON [ETL_ImportLogs] ([RecordType], [ProcessedAt] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    EXEC(N'ALTER TABLE [ETL_ImportLogs] ADD CONSTRAINT [CK_ETL_ImportLogs_RecordType] CHECK ([RecordType] IN (''Hotel'', ''Investor'', ''Presenter'', ''Participant''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    IF SCHEMA_ID(N'etl') IS NULL EXEC(N'CREATE SCHEMA [etl];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE etl.usp_ImportParticipants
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
            CASE UPPER(LTRIM(RTRIM(s.[Role]))) WHEN N''INVESTOR'' THEN N''Investor'' WHEN N''PRESENTER'' THEN N''Presenter'' ELSE N''Participant'' END,
            NULLIF(LTRIM(RTRIM(s.Name)), N''''),
            NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(s.Mobile)), N'' '', N''''), NCHAR(9), N''''), N''-'', N''''), N''.'', N''''), N''('', N''''), N'')'', N''''), N''''),
            NULLIF(LTRIM(RTRIM(s.Email)), N''''),
            NULLIF(LTRIM(RTRIM(s.Website)), N''''),
            NULLIF(LTRIM(RTRIM(s.Sector)), N''''),
            NULLIF(LTRIM(RTRIM(s.[Day])), N''''),
            NULLIF(LTRIM(RTRIM(s.[From])), N''''),
            NULLIF(LTRIM(RTRIM(s.[To])), N'''')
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
        CROSS APPLY (SELECT CASE WHEN r.Website LIKE N''%://%'' THEN r.Website ELSE N''https://'' + r.Website END AS Address) AS a
        CROSS APPLY (SELECT LOWER(LEFT(a.Address, CHARINDEX(N''://'', a.Address) - 1)) AS Scheme, SUBSTRING(a.Address, CHARINDEX(N''://'', a.Address) + 3, 400) AS Rest) AS b
        CROSS APPLY (SELECT PATINDEX(N''%[/?#]%'', b.Rest) AS Cut) AS c
        CROSS APPLY (SELECT CASE WHEN c.Cut = 0 THEN b.Rest ELSE LEFT(b.Rest, c.Cut - 1) END AS Host,
                            CASE WHEN c.Cut = 0 THEN N'''' ELSE SUBSTRING(b.Rest, c.Cut, 400) END AS Tail) AS d
        CROSS APPLY (SELECT CASE WHEN PATINDEX(N''%[?#]%'', d.Tail) = 0 THEN d.Tail ELSE LEFT(d.Tail, PATINDEX(N''%[?#]%'', d.Tail) - 1) END AS Path) AS e
        CROSS APPLY (SELECT b.Scheme + N''://'' + LOWER(d.Host) + CASE WHEN e.Path = N'''' THEN N''/'' ELSE e.Path END AS Tidy) AS f
        CROSS APPLY (SELECT CASE
            WHEN b.Scheme NOT IN (N''http'', N''https'') THEN 0
            WHEN d.Host COLLATE Latin1_General_BIN2 LIKE N''%[^a-zA-Z0-9.-]%'' THEN 0
            WHEN d.Host NOT LIKE N''%_._%'' OR d.Host LIKE N''.%'' OR d.Host LIKE N''%.'' OR d.Host LIKE N''-%'' OR d.Host LIKE N''%..%'' THEN 0
            WHEN d.Host COLLATE Latin1_General_BIN2 NOT LIKE N''%[^0-9.]%'' THEN 0
            WHEN d.Host LIKE N''%.local'' OR d.Host LIKE N''%.localhost'' OR d.Host LIKE N''%.internal'' OR d.Host LIKE N''%.home.arpa'' THEN 0
            WHEN e.Path LIKE N''% %'' OR LEN(f.Tidy) > 300 THEN 0
            ELSE 1 END AS Ok) AS web
        WHERE r.Website IS NOT NULL;

        -- 4. The first rule a row breaks is why it''s rejected.
        UPDATE #Rows SET Problem = CASE
            WHEN RecordType = N''Participant'' THEN N''The role must be Investor or Presenter.''
            WHEN Name IS NULL THEN N''The name is missing.''
            WHEN LEN(Name) > 150 THEN N''The name is longer than 150 characters.''
            WHEN Mobile IS NULL THEN N''The mobile number is missing.''
            WHEN LEN(CASE WHEN LEFT(Mobile, 1) = N''+'' THEN SUBSTRING(Mobile, 2, 60) ELSE Mobile END) NOT BETWEEN 7 AND 15
              OR (CASE WHEN LEFT(Mobile, 1) = N''+'' THEN SUBSTRING(Mobile, 2, 60) ELSE Mobile END) COLLATE Latin1_General_BIN2 LIKE N''%[^0-9]%''
                THEN N''The mobile number should have 7 to 15 digits, optionally starting with +.''
            WHEN Email IS NOT NULL AND (LEN(Email) > 254 OR Email NOT LIKE N''_%@%_'' OR Email LIKE N''%@%@%'')
                THEN N''The email address isn''''t valid.''
            WHEN WebsiteOk = 0 THEN N''The website isn''''t a public web address, like efgholding.com.''
            WHEN SectorText IS NULL THEN N''The sector is missing.''
            WHEN SectorId IS NULL THEN LEFT(N''There''''s no sector called '' + SectorText + N''.'', 400)
            WHEN DayText IS NULL THEN N''The day is missing.''
            WHEN [Day] IS NULL THEN N''The day must be a date like 2026-11-08.''
            WHEN FromText IS NULL OR ToText IS NULL THEN N''Both From and To are needed.''
            WHEN StartTime IS NULL OR EndTime IS NULL THEN N''From and To must be times like 13:00 or 1:00 PM.''
            WHEN DATEPART(SECOND, StartTime) <> 0 OR DATEPART(SECOND, EndTime) <> 0 THEN N''Times must be whole minutes.''
            WHEN EndTime <= StartTime THEN N''To must be later than From.''
            WHEN DATEDIFF(MINUTE, StartTime, EndTime) < 60 THEN N''The hours are shorter than a one-hour meeting.''
        END;

        BEGIN TRANSACTION;

        -- 5. Who each good row is about. Names are unique within a role, whatever their case.
        UPDATE r SET ParticipantId = i.Id FROM #Rows AS r JOIN dbo.Investors AS i WITH (UPDLOCK, HOLDLOCK) ON i.Name = r.Name
        WHERE r.Problem IS NULL AND r.RecordType = N''Investor'';
        UPDATE r SET ParticipantId = p.Id FROM #Rows AS r JOIN dbo.Presenters AS p WITH (UPDLOCK, HOLDLOCK) ON p.Name = r.Name
        WHERE r.Problem IS NULL AND r.RecordType = N''Presenter'';
        UPDATE #Rows SET IsNew = 1 WHERE Problem IS NULL AND ParticipantId IS NULL;

        -- New participants get the contact details of their first good row.
        INSERT INTO dbo.Investors (Name, Mobile, Email, Website, ConcurrencyStamp)
        SELECT Name, Mobile, Email, Website, NEWID()
        FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY r.Name ORDER BY r.Id) AS Position FROM #Rows AS r WHERE r.IsNew = 1 AND r.RecordType = N''Investor'') AS firsts
        WHERE Position = 1;
        INSERT INTO dbo.Presenters (Name, Mobile, Email, Website, ConcurrencyStamp)
        SELECT Name, Mobile, Email, Website, NEWID()
        FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY r.Name ORDER BY r.Id) AS Position FROM #Rows AS r WHERE r.IsNew = 1 AND r.RecordType = N''Presenter'') AS firsts
        WHERE Position = 1;

        UPDATE r SET ParticipantId = i.Id FROM #Rows AS r JOIN dbo.Investors AS i ON i.Name = r.Name WHERE r.IsNew = 1 AND r.RecordType = N''Investor'';
        UPDATE r SET ParticipantId = p.Id FROM #Rows AS r JOIN dbo.Presenters AS p ON p.Name = r.Name WHERE r.IsNew = 1 AND r.RecordType = N''Presenter'';

        -- 6. Hours they already have, or that an earlier row of this file already gave, add nothing.
        SELECT N''Investor'' COLLATE Latin1_General_100_CI_AS AS RecordType, a.InvestorId AS ParticipantId, a.SectorId, a.[Date] AS [Day], a.StartTime, a.EndTime
        INTO #Existing
        FROM dbo.InvestorAvailability AS a WHERE a.InvestorId IN (SELECT ParticipantId FROM #Rows WHERE RecordType = N''Investor'')
        UNION ALL
        SELECT N''Presenter'', a.PresenterId, a.SectorId, a.[Date], a.StartTime, a.EndTime
        FROM dbo.PresenterAvailability AS a WHERE a.PresenterId IN (SELECT ParticipantId FROM #Rows WHERE RecordType = N''Presenter'');

        UPDATE r SET Status = CASE
            WHEN r.Problem IS NOT NULL THEN N''Rejected''
            WHEN EXISTS (SELECT 1 FROM #Existing AS x
                         WHERE x.RecordType = r.RecordType AND x.ParticipantId = r.ParticipantId AND x.SectorId = r.SectorId AND x.[Day] = r.[Day]
                           AND x.StartTime <= r.StartTime AND r.EndTime <= x.EndTime) THEN N''Skipped''
            WHEN EXISTS (SELECT 1 FROM #Rows AS earlier
                         WHERE earlier.Id < r.Id AND earlier.Problem IS NULL AND earlier.RecordType = r.RecordType AND earlier.ParticipantId = r.ParticipantId
                           AND earlier.SectorId = r.SectorId AND earlier.[Day] = r.[Day]
                           AND earlier.StartTime <= r.StartTime AND r.EndTime <= earlier.EndTime) THEN N''Skipped''
            ELSE N''Inserted'' END
        FROM #Rows AS r;

        -- 7. Merge the new hours with what''s there, sector by sector and day by day, so overlapping or touching
        --    hours become one stretch, the way saving the form does.
        SELECT x.RecordType, x.ParticipantId, x.SectorId, x.[Day], x.StartTime, x.EndTime
        INTO #Windows
        FROM #Existing AS x
        WHERE EXISTS (SELECT 1 FROM #Rows AS r WHERE r.Status = N''Inserted'' AND r.RecordType = x.RecordType AND r.ParticipantId = x.ParticipantId
                        AND r.SectorId = x.SectorId AND r.[Day] = x.[Day])
        UNION ALL
        SELECT r.RecordType, r.ParticipantId, r.SectorId, r.[Day], r.StartTime, r.EndTime FROM #Rows AS r WHERE r.Status = N''Inserted'';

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
        WHERE EXISTS (SELECT 1 FROM #Merged AS m WHERE m.RecordType = N''Investor'' AND m.ParticipantId = a.InvestorId AND m.SectorId = a.SectorId AND m.[Day] = a.[Date]);
        INSERT INTO dbo.InvestorAvailability (InvestorId, SectorId, [Date], StartTime, EndTime)
        SELECT ParticipantId, SectorId, [Day], StartTime, EndTime FROM #Merged WHERE RecordType = N''Investor'';

        DELETE a FROM dbo.PresenterAvailability AS a
        WHERE EXISTS (SELECT 1 FROM #Merged AS m WHERE m.RecordType = N''Presenter'' AND m.ParticipantId = a.PresenterId AND m.SectorId = a.SectorId AND m.[Day] = a.[Date]);
        INSERT INTO dbo.PresenterAvailability (PresenterId, SectorId, [Date], StartTime, EndTime)
        SELECT ParticipantId, SectorId, [Day], StartTime, EndTime FROM #Merged WHERE RecordType = N''Presenter'';

        -- Anyone whose hours changed gets a new concurrency stamp, so a form opened before the import can''t
        -- quietly save over it.
        UPDATE i SET ConcurrencyStamp = NEWID() FROM dbo.Investors AS i
        WHERE i.Id IN (SELECT ParticipantId FROM #Rows WHERE Status = N''Inserted'' AND RecordType = N''Investor'' AND IsNew = 0);
        UPDATE p SET ConcurrencyStamp = NEWID() FROM dbo.Presenters AS p
        WHERE p.Id IN (SELECT ParticipantId FROM #Rows WHERE Status = N''Inserted'' AND RecordType = N''Presenter'' AND IsNew = 0);

        -- 8. One log row per file row, in file order: what was added, or why not.
        INSERT INTO dbo.ETL_ImportLogs (FileName, HotelNameInserted, ParticipantNameInserted, RecordType, Detail, ProcessedAt, Status)
        SELECT
            @FileName,
            NULL,
            LEFT(r.Name, 150),
            r.RecordType,
            LEFT(CASE
                WHEN r.Status = N''Rejected'' THEN r.Problem
                ELSE CASE WHEN r.Status = N''Skipped'' THEN N''Already has '' WHEN r.IsNew = 1 THEN N''New, with '' ELSE N''Added '' END
                     + r.SectorName + N'' on '' + FORMAT(r.[Day], N''ddd d MMM'', N''en-US'') + N'', ''
                     + FORMAT(CAST(r.StartTime AS DATETIME2(0)), N''h:mm tt'', N''en-US'') + N'' – ''
                     + FORMAT(CAST(r.EndTime AS DATETIME2(0)), N''h:mm tt'', N''en-US'')
            END, 400),
            @ProcessedAt,
            r.Status
        FROM #Rows AS r
        ORDER BY r.Id;

        DELETE FROM etl.ParticipantStaging WHERE FileName = @FileName;

        COMMIT TRANSACTION;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261107105918_ParticipantImport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261107105918_ParticipantImport', N'10.0.14');
END;

COMMIT;
GO

