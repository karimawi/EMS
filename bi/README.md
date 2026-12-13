# EMS business-intelligence artifacts

Open `EMS.BI.sln` in Visual Studio with the **Microsoft Reporting Services Projects** and **SQL Server Integration
Services Projects** extensions. Both projects work against the database the web app creates (its EF Core migrations
also create the `rpt` reporting schema used here).

| Project | What it delivers |
|---|---|
| `Ems.Reports` (SSRS) | `MeetingSchedule.rdl`: a KPI ribbon (room utilization and meeting outcomes), the high-interest sectors, then every reserved time slot with its investor, presenter, hotel, conference room and outcome |
| `Ems.HotelImport` (SSIS) | `HotelImport.dtsx`: loads hotel CSV files from a watch folder into `dbo.Hotels`, logs every row to `dbo.ETL_ImportLogs` and archives each file |
| `Ems.ParticipantImport` (SSIS) | `ParticipantImport.dtsx`: loads investor and presenter CSV files (one row per sector, day and hours), checks every row against the web app's rules in `etl.usp_ImportParticipants`, logs every row with what happened or why not, and archives each file |
| `sample-data/hotels` | Four hotel files, one hotel per file, ready for the package (and for the web app's **Import CSV**) |
| `sample-data/participants` | New investors, new presenters, and a file of rows that break the rules, to see each rejection reason |

## SSRS: meeting schedule report

* **Layout.** Landscape letter. The first page opens with a KPI ribbon: **room utilization** (booked room-hours ÷
  total room-hours, with the hours behind it), then how many meetings were checked in and how many ended in deal
  interest, a follow-up or no match, and the interest rate (deals and follow-ups out of the meetings with a result).
  Under it, **high-interest sectors** lists each sector's meetings and outcomes, the most deals and follow-ups first.
  Then the schedule: meetings grouped by hotel, then by conference room, listed by time with the investor's and
  presenter's names and mobiles, the sector and the outcome, with deal interest and follow-ups in bold green. Hotel
  and room headings repeat on continuation pages; every page carries the filter summary and "Page X of Y".
* **Days.** The event can run over several days. The schedule groups by day first, each day under a green band with
  its meeting count, and starts each day on a new page.
* **Parameters.** *Day*, *Hotel* and *Sector*, each defaulting to "All". Their lists come from `rpt.usp_DayOptions`
  (every day with a room slot), `rpt.usp_HotelOptions` and `rpt.usp_SectorOptions`, so new days, hotels and sectors
  appear without editing the report.
* **Data.** `rpt.usp_MeetingSchedule @HotelId, @SectorId, @MeetingDate` over the `rpt.vw_MeetingSchedule` view
  (confirmed reservations only, each with its `MeetingDate`, its `Outcome` and a readable `OutcomeLabel`). The ribbon
  comes from `rpt.usp_EventKpis @HotelId, @MeetingDate` (one row) and the sector table from
  `rpt.usp_SectorInterest @HotelId, @MeetingDate`. Both follow the Day and Hotel parameters only: room-hours don't
  belong to a sector, so the ribbon always covers every sector. The report
  depends on that contract rather than on the tables, so the schema can evolve without breaking deployed reports. The
  web app's **Meeting report** page shows the same grouping, and its dashboard the same KPIs.
* **Data source.** `EMS.rds` points at `(localdb)\MSSQLLocalDB` with Windows authentication, which suits preview in
  Visual Studio. A report server cannot reach a per-user LocalDB, so before deploying point it at the SQL Server
  instance that hosts the EMS database.
* **Deploy.** Set *TargetServerURL* in the project properties (default `http://localhost/ReportServer`) and deploy. The
  report lands at `/EMS/MeetingSchedule`; set `Reporting:ReportServerUrl` in the web app's `appsettings.json` and the
  **Meeting report** page embeds it, filtered by the same day, hotel and sector, with PDF and Excel links.

## SSIS: hotel import

```
Make the archive folder (SourceFolder\Archive)
└── Each hotel file (Foreach loop over SourceFolder\FileSpec)
    ├── Load hotel file (data flow)
    │   Read hotel CSV ─► Normalize values ─► Drop incomplete rows ─► Skip existing hotels ─► Copy ─► Insert new hotels
    │                                            │                       │ (lookup)            │      (fast load)
    │                                            │ Incomplete            │ Match               └─► Log inserted rows ─► dbo.ETL_ImportLogs
    │                                            └─► Log rejected rows   └─► Log skipped rows ───────────────────────► dbo.ETL_ImportLogs
    └── Archive hotel file (on success: move it into SourceFolder\Archive)
```

* **File format.** UTF-8, RFC 4180 quoting, header `Name,City,Address,Phone,Email,StarRating`. Name and City are
  required; the rest may be empty. This is the same format the web app imports.
* **Normalize values.** Trims every value, turns blank optional values into NULL, strips spaces, dashes, dots and
  brackets from phone numbers (as the app does) and converts the star rating to an integer. A non-numeric rating
  leaves the hotel unrated instead of failing the file.
* **Drop incomplete rows.** Rows without a name or a city leave through the *Incomplete* output.
* **Skip existing hotels.** A full-cache lookup on the upper-cased name. Upper-casing both sides mirrors the
  case-insensitive unique index on `dbo.Hotels.Name`, which a plain (case-sensitive) SSIS lookup would not. The cache
  is rebuilt for every file, so a hotel repeated in a later file is skipped too. Rerunning the package is therefore
  safe and never creates duplicates.
* **Insert new hotels.** OLE DB fast load into `dbo.Hotels` with `CHECK_CONSTRAINTS`, so the table's rules (such as
  the 1–5 star rating) still hold during bulk insert.
* **Audit trail.** Every row ends up in `dbo.ETL_ImportLogs` as `Inserted`, `Skipped` (already there) or `Rejected`
  (no name or city), with the `FileName`, the `HotelNameInserted` and `ProcessedAt`. ProcessedAt is when that file's
  load started, in UTC, so all rows of one file in one run share it. A multicast sends each new hotel to both
  `dbo.Hotels` and the log. The table comes with the web app's migrations, with a check constraint on `Status`.
* **Archive.** Once a file has loaded, a File System Task moves it into `SourceFolder\Archive`, so the next run
  doesn't load it again. The loop doesn't look in subfolders. A file that fails to load stays where it is.

### The web side: dropzone and ingestion history

The **Hotels** page has an **SSIS CSV ingestion** panel. Files dropped on it are read the way the package will read
them (a missing column or an empty file is refused on the spot) and saved into the watch folder, never overwriting a
file that's still waiting. It lists what's waiting, and shows each file SSIS has processed with what happened to every
row. SSIS writes the log table directly, so the panel checks it every five seconds. A waiting file can be removed
from the folder before the package loads it; the app only deletes a `.csv` file it finds in the folder itself, never
one in Archive or anywhere else. On Windows, a file SSIS is reading at that moment can't be deleted, so it stays and
gets loaded.

Point `Ssis:WatchFolder` (in `appsettings.json`, or the `Ssis__WatchFolder` environment variable) at the package's
SourceFolder as the web server reaches it: the same folder when both run on one machine, or a share. On Windows it
defaults to the package's own default, `C:\EMS\Import\Hotels`, so the two meet with no setup. In Docker the app
saves to a volume; set `EMS_SSIS_INBOX` in `.env` to a folder on the server that the SSIS machine can reach.

### Running it

1. Copy `sample-data\hotels\*.csv` to `C:\EMS\Import\Hotels` (or drop them on the Hotels page), or set the
   **SourceFolder** parameter to another folder.
2. If your database is not `(localdb)\MSSQLLocalDB` / `EMS`, change the **EmsConnectionString** parameter
   (it needs the [Microsoft OLE DB Driver for SQL Server](https://learn.microsoft.com/sql/connect/oledb/download-oledb-driver-for-sql-server)).
   Run the web app against that database once first, so its migrations create `dbo.ETL_ImportLogs`.
3. Right-click `HotelImport.dtsx` and choose **Execute Package**, or deploy the project to SSISDB and run it from
   SQL Server Management Studio or a SQL Agent job. A job step every few minutes turns the folder into a true
   drop-and-forget inbox.

All four sample hotels are new to the sample event (its Hilton is Hilton Cairo Grand Nile, not Hilton Cairo), so the
first run inserts each of them. Copy the files in again and rerun the package: every row is logged as skipped this
time, which shows the rerun-safety in practice.

## SSIS: investor and presenter import

```
Make the archive folder (SourceFolder\Archive)
  └─► Each participant file (Foreach *.csv in SourceFolder)
        Clear earlier staging ─► Stage participant file ─► Check and apply the rows ─► Archive participant file
                                 (data flow)               (EXEC etl.usp_ImportParticipants)

Stage participant file:  Read participant CSV ─► Add the file name ─► Stage rows as text (etl.ParticipantStaging)
```

People take more checking than hotels: a name can repeat across rows, hours can overlap, sectors must exist, and
dates and times come as text. So the package does what SSIS is best at, moving a file's rows into the database as
they are, and leaves the rules to one set-based procedure, where they're easy to read and test.

* **File format.** `Role,Name,Mobile,Email,Website,Sector,Day,From,To`, in that order, with a header row. One row per
  sector, day and hours, so someone with three sectors has three rows. *Role* is `Investor` or `Presenter`, *Day* is
  `yyyy-mm-dd`, and *From* and *To* are times like `13:00` or `1:00 PM`. Contact details only matter on a new
  person's first good row; people who are already registered keep theirs.
* **Staging.** Every value lands as text in `etl.ParticipantStaging`, tagged with the file name, so a bad value never
  fails the load. A value longer than its staging column is cut short rather than failing the file; every real limit
  is shorter, so the checks still reject it.
* **Rules.** `etl.usp_ImportParticipants @FileName` checks each row in file order, and the first rule a row breaks is
  the reason it's rejected: the role, a name of at most 150 characters, a mobile of 7 to 15 digits (optionally with
  `+`, separators ignored), a valid email if given, a public web address if given (tidied as the app stores it), a
  sector that exists, a real date, real whole-minute times, To after From, and at least one hour. The mobile check
  is looser than the app's forms, which use each country's numbering plan (T-SQL has no such data): a number the
  procedure lets through can still be flagged when someone next edits that person in the app.
* **Applying.** In one transaction: new investors and presenters are registered (names are unique per role, whatever
  their case), and the new hours are merged with any hours already given for that sector on that day, so overlapping
  or touching hours become one stretch, exactly as saving the form does. Hours someone already has are skipped, so a
  file can be loaded again safely. Anyone whose hours changed gets a new concurrency stamp, so an edit form opened
  before the import can't quietly overwrite it. The staged rows are deleted at the end.
* **Audit trail.** One `dbo.ETL_ImportLogs` row per file row, with `RecordType` (`Investor`, `Presenter`, or
  `Participant` when the role couldn't be read), `ParticipantNameInserted`, `Status` and a `Detail`: what was added, or
  the reason for the rejection, like "There's no sector called Space Mining."
* **Web side.** The **Investors** and **Presenters** pages have the same kind of dropzone and history as the Hotels
  page. A dropped file must have exactly the nine columns in order, since SSIS reads them by position. It's saved
  with Windows line endings, which the flat file connection expects. Point `Ssis:ParticipantWatchFolder` at the
  package's SourceFolder (on Windows it defaults to `C:\EMS\Import\Participants`; in Docker set
  `EMS_SSIS_PARTICIPANT_INBOX`).

Run it like the hotel import: copy `sample-data\participants\*.csv` to `C:\EMS\Import\Participants` (or drop them on
the Investors page), check **EmsConnectionString**, and execute `ParticipantImport.dtsx`. The sample dates are 7 and 8
November 2026; change them to the days of your event. Against the sample event, Algebra Ventures and Vezeeta are
already there, so their rows add hours to them instead of registering them again, and everyone else is new.
`needs-fixing.csv` registers an investor called CIB (the sample event's is Commercial International Bank (CIB), a
different name) with two sets of hours, which a second run skips as already there, and rejects the other eight rows,
one for each kind of mistake.

## How these files were verified

The development environment for this repository has no Windows or SSDT tooling, so the artifacts were authored
directly in their SSDT file formats and verified as follows:

* **Report.** Rendered with the RDL processing engine (ReportViewerCore) against SQL Server 2022 data from the
  `rpt` procedures. That compiles the expressions and processes groups, sorting and parameters; Excel, Word, HTML and
  CSV output was produced without warnings. The HTML output was also checked visually. (PDF export needs a Windows
  text-shaping library, which every report server has.)
* **Package.** Well-formed `PackageFormatVersion 8` XML (SQL Server 2016 and later), plus an automated check that every
  lineage reference, expression reference, path, connection manager, variable and parameter resolves and that column
  types agree across each mapping, including the three log destinations and the multicast. The log table, its
  constraint and the panel that reads it were tested against SQL Server 2022, with rows shaped exactly like the
  package's. The package has not been opened in the SSIS designer here; if the designer offers to
  refresh metadata on first open, accept it. The designer also lays the tasks out automatically, because no layout
  information is stored.
* **Participant import.** The same automated check passes for `ParticipantImport.dtsx`. `etl.usp_ImportParticipants`
  is covered by tests against SQL Server 2022 that stage rows the way the data flow does and run it the way the
  Execute SQL task does: new people, merged and skipped hours, every rejection reason, a rerun of the same file, and
  that imported people can be booked straight away. The three sample files were also run through it.
