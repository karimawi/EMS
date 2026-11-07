# EMS business-intelligence artifacts

Open `EMS.BI.sln` in Visual Studio with the **Microsoft Reporting Services Projects** and **SQL Server Integration
Services Projects** extensions. Both projects work against the database the web app creates (its EF Core migrations
also create the `rpt` reporting schema used here).

| Project | What it delivers |
|---|---|
| `Ems.Reports` (SSRS) | `MeetingSchedule.rdl`: a KPI ribbon (room utilization and meeting outcomes), the high-interest sectors, then every reserved time slot with its investor, presenter, hotel, conference room and outcome |
| `Ems.HotelImport` (SSIS) | `HotelImport.dtsx`: loads hotel CSV files from a folder into `dbo.Hotels` |
| `sample-data/hotels` | Four hotel files, one hotel per file, ready for the package (and for the web app's **Import CSV**) |

## SSRS: meeting schedule report

* **Layout.** Landscape letter. The first page opens with a KPI ribbon: **room utilization** (booked room-hours ÷
  total room-hours, with the hours behind it), then how many meetings were checked in and how many ended in deal
  interest, a follow-up or no match, and the interest rate (deals and follow-ups out of the meetings with a result).
  Under it, **high-interest sectors** lists each sector's meetings and outcomes, the most deals and follow-ups first.
  Then the schedule: meetings grouped by hotel, then by conference room, listed by time with the investor's and
  presenter's names and mobiles, the sector and the outcome, with deal interest and follow-ups in bold green. Hotel
  and room headings repeat on continuation pages; every page carries the filter summary and "Page X of Y".
* **Parameters.** *Hotel* and *Sector*, each defaulting to "All". Their lists come from `rpt.usp_HotelOptions` and
  `rpt.usp_SectorOptions`, so new hotels and sectors appear without editing the report.
* **Data.** `rpt.usp_MeetingSchedule @HotelId, @SectorId` over the `rpt.vw_MeetingSchedule` view (confirmed
  reservations only, each with its `Outcome` and a readable `OutcomeLabel`). The ribbon comes from
  `rpt.usp_EventKpis @HotelId` (one row) and the sector table from `rpt.usp_SectorInterest @HotelId`. Both follow the
  Hotel parameter only: room-hours don't belong to a sector, so the ribbon always covers every sector. The report
  depends on that contract rather than on the tables, so the schema can evolve without breaking deployed reports. The
  web app's **Meeting report** page shows the same grouping, and its dashboard the same KPIs.
* **Data source.** `EMS.rds` points at `(localdb)\MSSQLLocalDB` with Windows authentication, which suits preview in
  Visual Studio. A report server cannot reach a per-user LocalDB, so before deploying point it at the SQL Server
  instance that hosts the EMS database.
* **Deploy.** Set *TargetServerURL* in the project properties (default `http://localhost/ReportServer`) and deploy. The
  report lands at `/EMS/MeetingSchedule`; set `Reporting:ReportServerUrl` in the web app's `appsettings.json` and the
  **Meeting report** page embeds it, filtered by the same hotel and sector, with PDF and Excel links.

## SSIS: hotel import

```
Each hotel file (Foreach loop over SourceFolder\FileSpec)
└── Load hotel file (data flow)
    Read hotel CSV ─► Normalize values ─► Drop incomplete rows ─► Skip existing hotels ─► Insert new hotels
                                                   └─ Incomplete           (lookup)    (no match only, fast load)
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

### Running it

1. Copy `sample-data\hotels\*.csv` to `C:\EMS\Import\Hotels`, or set the **SourceFolder** parameter to that folder.
2. If your database is not `(localdb)\MSSQLLocalDB` / `EMS`, change the **EmsConnectionString** parameter
   (it needs the [Microsoft OLE DB Driver for SQL Server](https://learn.microsoft.com/sql/connect/oledb/download-oledb-driver-for-sql-server)).
3. Right-click `HotelImport.dtsx` and choose **Execute Package**, or deploy the project to SSISDB and run it from
   SQL Server Management Studio or a SQL Agent job.

Three of the sample hotels are new. `hilton-cairo.csv` already exists in the seeded database and is skipped, which
shows the rerun-safety in practice.

## How these files were verified

The development environment for this repository has no Windows or SSDT tooling, so the artifacts were authored
directly in their SSDT file formats and verified as follows:

* **Report.** Rendered with the RDL processing engine (ReportViewerCore) against SQL Server 2022 data from the
  `rpt` procedures. That compiles the expressions and processes groups, sorting and parameters; Excel, Word, HTML and
  CSV output was produced without warnings. The HTML output was also checked visually. (PDF export needs a Windows
  text-shaping library, which every report server has.)
* **Package.** Well-formed `PackageFormatVersion 8` XML (SQL Server 2016 and later), plus an automated check that every
  lineage reference, expression reference, path, connection manager, variable and parameter resolves and that column
  types agree across each mapping. The package has not been opened in the SSIS designer here; if the designer offers to
  refresh metadata on first open, accept it. The designer also lays the tasks out automatically, because no layout
  information is stored.
