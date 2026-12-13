# EFG Events

> **An interview assessment, shared with permission.** I built this event management system as the technical task in
> my interviews with EFG Holding, and EFG Holding allowed me to publish it. It isn't an official EFG Holding product,
> and EFG Holding hasn't reviewed or endorsed it. EFG Holding's name and logo, and the names, logos and trademarks of
> the hotels and companies in the sample data, belong to their owners: see
> [Names, logos and trademarks](#names-logos-and-trademarks).

**[Open the live demo](https://ems.wkar.im).** It runs entirely in your browser, with nothing to sign up for, and
whatever you change is saved in your browser only.

An event management system (EMS) that schedules one-hour meetings between **presenters** (companies looking for
investment) and **investors**, in conference rooms across several hotels. A meeting only happens when both sides
share the sector, both are free for the whole hour, and a room is free at that time. Nothing can ever be
double-booked.

Built with **.NET 10**, **EF Core 10** on **SQL Server**, **Blazor** (interactive server) with **MudBlazor**, an
**SSRS** report and an **SSIS** package. The live demo is the same app compiled to **WebAssembly**, with **SQLite**
running in the page. It's dressed in EFG Holding's green with square corners throughout, and it works on a phone as
well as on a desktop.

![Dashboard](docs/screenshots/dashboard.png)

## The live demo

The demo at [ems.wkar.im](https://ems.wkar.im) is a static site on Vercel, with no server or database behind it that
could go to sleep or fill up. The pages, the application services and the EF Core data layer are compiled to
WebAssembly and run in your browser, against a SQLite database inside the page.

* **Your changes stay with you.** It starts from the sample event and, after every change, saves a copy of its
  database in your browser (IndexedDB). A reload, another tab or another visit picks up where you left off. Nobody
  else sees your changes, and **Reset demo** in the banner starts over from the sample event.
* **It's the same app.** Every page, rule and service is the code the full app runs. Only what a browser can't do is
  swapped for a stand-in, all of them in [`src/Ems.Demo`](src/Ems.Demo):

| | The app | The demo |
|---|---|---|
| Database | SQL Server, through the EF Core migrations | SQLite in the page, created from the same model, as the tests do |
| Company logos | Fetched from each website and squared with SkiaSharp | Shown straight from Google's favicon service, the app's last resort; uploads kept as they are |
| SSIS dropzones | Save files to the package's watch folder | Keep files in the page, listed as waiting, since there's no SSIS to load them |
| SSRS | The deployed report, embedded on the report page | The in-app report, with printing and CSV export |
| Calendar files | Served as links, which phones hand to their calendar | Built in the page and downloaded |
| Live updates | Across every open browser | Within one tab |
| Event days | The sample event starts on `Event:Date`, or the day the database is created | The sample event starts on the day you first open it |

The first visit downloads about 10 MB (the .NET runtime, EF Core, SQLite and the phone numbering plans). Your browser
keeps it, so later visits start in a few seconds.

## The brief, page by page

| Brief | Where | What you get |
|---|---|---|
| 1. Hotel information | **Hotels & rooms** (`/hotels`) | Hotels with their conference rooms and each room's one-hour slots, day by day. Slots come from an analog clock picker, singly or as an hourly range ("1 PM to 4 PM" gives 1–2, 2–3 and 3–4), on one or several days at once, with an overlap preview. Free and occupied slots are told apart at a glance, and each hotel's icon comes from its website. |
| 2. Investor information | **Investors** (`/investors`) | Name, mobile (a country, then the number as it's written there, checked against that country's numbering plan), e-mail and website, then the sectors to meet about, picked from a grid of tiles with an icon each, and the day and hours for each one, such as Finance 10 AM–1 PM and Retail 4 PM–8 PM. A live timeline shows the result. The company's icon is pulled from its website automatically. Investors can also come in bulk through SSIS. |
| 3. Presenter information | **Presenters** (`/presenters`) | The same form and directory, for presenting companies. |
| 4. Reservation | **Book a meeting** (`/reservations/new`) | Look up the investor, pick one of their sectors, and see only the hours, day by day, that have a free room and at least one matching presenter. Pick the presenter, then a hotel, then only the rooms free at that hour, and confirm. Presenters in the sector who can't make any hour are listed with the reason. A booked meeting opens in a pop-up where its day, time and room can change. |
| 5. Report (SSRS) | **Meeting report** (`/report`) + [`bi/Ems.Reports`](bi/README.md) | Every reserved slot with investor, presenter, hotel, conference room and outcome, grouped by day, hotel and room. The SSRS version (`MeetingSchedule.rdl`) opens with a KPI ribbon (room utilization, check-ins, deals, follow-ups, the interest rate) and the high-interest sectors, and embeds on the same page once deployed. In the app the report can be printed or exported to CSV. |
| 6. SSIS package | [`bi/Ems.HotelImport`](bi/README.md) + **Hotels & rooms** | `HotelImport.dtsx` loads every hotel CSV in a watch folder into `dbo.Hotels`, one hotel per line, and can be rerun safely. It logs every row to `dbo.ETL_ImportLogs` (inserted, skipped or rejected) and archives each file. The Hotels page drops CSV files into that folder and shows the ingestion history live. A second package, `ParticipantImport.dtsx`, does the same for investors and presenters. |

The sample event is a three-day Egyptian investment conference that starts on the event's first day (`Event:Date`,
or the day the database is created): eight Cairo and Alexandria hotels, eight investors and ten presenting companies
with their real websites and switchboard numbers, and nine made-up meetings already booked, leaving plenty of room
for matching and the auto-scheduler. The brief's own example
(Hilton's rooms, CIB and Oltob meeting at 1 PM) is what the automated tests build on, and the manual test cases rebuild
it on an empty event before moving on to the sample event.

**Manual test cases.** [`docs/EMS-Manual-Test-Cases.pdf`](docs/EMS-Manual-Test-Cases.pdf) holds 115 step-by-step
cases traced to every requirement of the brief and every feature around it, with the result each must produce:
boundaries, wrong input, and two people booking at once. Its source is
[`docs/manual-tests/manual-test-cases.html`](docs/manual-tests/manual-test-cases.html).

| | |
|---|---|
| ![Booking](docs/screenshots/book-meeting.png) | ![Why presenters can't meet](docs/screenshots/why-not.png) |
| ![Sector tiles](docs/screenshots/sector-tiles.png) | ![Sector icon picker](docs/screenshots/sector-picker.png) |
| ![Clock picker](docs/screenshots/clock-picker.png) | ![Website icon](docs/screenshots/website-icon.png) |
| ![Hotels](docs/screenshots/hotels.png) | ![Room board](docs/screenshots/room-board.png) |
| ![Calendar invites and WhatsApp](docs/screenshots/invites.png) | ![Meeting report](docs/screenshots/report.png) |
| ![Auto-scheduler](docs/screenshots/auto-scheduler.png) | ![Dark mode](docs/screenshots/dashboard-dark.png) |
| ![On a phone](docs/screenshots/phones.png) | ![Splash screen](docs/screenshots/splash.png) |

## Business rules

* **Meetings and slots last exactly one hour.** Times are half-open ranges, so back-to-back slots (1–2 and 2–3 PM)
  touch without overlapping. Slots in one room never overlap.
* **Every time is on a day of the event.** Times on different days never overlap or touch, so every rule below holds
  day by day without saying so: an investor free on Saturday and a presenter free on Sunday never meet, and a
  meeting on Saturday is no reason to hurry on Sunday. The days are the ones the hotels have slots on.
* **An investor and a presenter can meet at a time** when both have an availability window for the *same sector*
  that covers the whole hour, neither has another confirmed meeting overlapping it, a room slot is free at that
  hour, and they have not met yet (a company pitches to an investor once). One class, `MeetingRules`, defines this;
  the booking screen, the server-side check and the auto-scheduler all ask it, so they cannot disagree.
* **Occupied is derived, never stored twice.** A room slot, an investor or a presenter is occupied for an hour while a
  confirmed reservation covers it. Cancelling frees all three, and the cancelled meeting stays in the history.
* **Double booking is impossible, even with two people booking at once.** Every rule is checked again on the server
  when you confirm. The database also allows only one confirmed reservation per slot (a filtered unique index).
  Each investor and presenter carries an optimistic-concurrency stamp that every booking renews, so of two sessions
  racing to book the same person, only the first can save; the second is told, not double-booked.
* **Availability stays consistent.** Overlapping or touching windows of one sector on one day are merged, so Finance
  10–12 and Finance 11–1 become Finance 10–1. A window must be at least one meeting long, and it cannot be narrowed underneath
  a confirmed meeting.
* **Names are unique, ignoring case.** No two hotels share a name, nor two investors, two presenters, two sectors or
  two rooms of one hotel: "Hilton" and "hilton" are the same hotel. The unique indexes enforce this on any SQL Server,
  because text columns pin a case-insensitive collation instead of inheriting the server's default.
* **History is protected.** A hotel, room, slot or participant with confirmed meetings cannot be deleted until those
  meetings are cancelled.

## Beyond the brief

| | |
|---|---|
| ![Back-to-back hotel change warning](docs/screenshots/booking-travel.png) | ![Ctrl+K command palette](docs/screenshots/command-palette.png) |
| ![Lobby TV](docs/screenshots/lobby-tv.png) | ![Printable schedule](docs/screenshots/schedule-sheet.png) |
| ![Recording meeting outcomes](docs/screenshots/schedule-outcomes.png) | ![Outcomes ribbon](docs/screenshots/outcomes-ribbon.png) |
| ![SSRS KPI ribbon](docs/screenshots/ssrs-kpis.png) | ![SSIS ingestion](docs/screenshots/ssis-ingestion.png) |

* **Several event days.** Slots go on one or more days at once, and a calendar adds a day to the event. Each set of
  a participant's hours has its own day. Booking groups the hours by day; the schedule, the report and SSRS filter by
  day, and the room board shows one day at a time. The auto-scheduler works day by day, and invites, WhatsApp and
  email give each meeting's own date. The lobby moves on to the next day once today's meetings are over.
* **A pop-up for every meeting, and moving it.** Clicking a meeting on the schedule, or a booked tile on the room
  board, opens everything about it: when, where, the sector, both contacts, notes, its outcome. **Edit** moves it to
  another day, hour or room, offering only times when both people are open to its sector, free of other meetings,
  and a room is free. The investor, presenter and sector are locked, with a note that changing them means cancelling
  and booking again. Every rule is checked again on save, and a meeting that took place stays where it was.
* **On now and just finished.** The dashboard lists today's meetings that are running or ended within the hour, each
  with its outcome one click away (click again to set it back), so the outcomes get recorded as people walk out.
* **A red line for now.** Every timeline of today, down to the slim ones in the directories, and the room board mark
  the current time with a red line that moves every minute.
* **Email confirmations.** Next to WhatsApp, an email to either side opens in the organizer's own mail app with a
  more formal confirmation already written: the date, the time and time zone, the venue, the sector and a link to the
  calendar invite.
* **SSIS for investors and presenters.** `ParticipantImport.dtsx` stages each CSV (one row per sector, day and hours)
  and hands it to `etl.usp_ImportParticipants`, which checks every row against the same rules as the forms. It
  registers new people, merges their hours, skips what's already there and rejects the rest with a plain reason,
  all logged. The Investors and Presenters pages have their own dropzone and history.
* **Back-to-back hotel changes.** The rules allow CIB at Hilton from 1 to 2 and at another hotel from 2 to 3, but
  nobody crosses Cairo in no time. When booking, hotels come ranked by where the investor and the presenter are just
  before and just after the hour: one they're already in is marked *Recommended*, and one that leaves them less than
  30 minutes to change hotels gets an amber warning, repeated next to the venue before confirming. It warns rather
  than blocks, since the organizer may know better.
* **Ctrl+K command palette.** Searches the whole event from anywhere: people, meetings, hotels, rooms, sectors and
  pages. Every word has to match, so "CIB Oltob" finds their meeting, and "1pm" or "13:00" finds what starts then.
  Each result opens where it's most useful: an investor goes straight into booking, a meeting opens the schedule
  filtered to that pair.
* **Lobby TV** (`/lobby`). A dark departures board for the screen in each hotel's lobby: what's on in every room now
  with a live progress bar, what's up next with a countdown, and the rest of the day. It updates the moment a meeting
  is booked or cancelled, and once today's meetings are over it moves on to the next day of the event. The rest of the
  day shows only as many rows as the screen has room for: if two fit, it shows two, and pages through the others
  every ten seconds. A time line pinned under the rows marks the hours on screen with a window that glides along as
  the pages turn and fills up as the next turn comes, with a square for each page next to the heading. `?at=10:20`
  previews it at another time of day, and `?day=2026-11-08` on another day.
* **Printable schedules.** Each investor and presenter has a branded A4 page with their logo, mobile, sectors and
  hours, and every meeting in order with who it's with and where. Between meetings it notes free time and hotel
  changes, in amber when there's no time to get there. **Save as PDF** prints it edge to edge; **Save as image**
  draws a PNG to send on WhatsApp. Both work offline, without keys.
* **Meeting outcomes and KPIs.** On the day, each meeting moves from Scheduled to Checked in, then Deal interest,
  Follow-up requested or No match, recorded from the schedule. The dashboard and the SSRS report show room
  utilization (booked room-hours out of the total), the outcomes, the interest rate and the sectors drawing the most
  interest. A meeting that took place can't be cancelled, and the database won't let a cancelled one have an outcome.
* **SSIS dropzone and audit trail.** Hotel CSV files dropped on the Hotels page are read the way the package will read
  them, refused on the spot if they wouldn't load, and saved into its watch folder. The panel lists what's waiting,
  with a button to take a file dropped by mistake back out before SSIS loads it, and, from `dbo.ETL_ImportLogs`, what
  SSIS did with every row of every file, checking every few seconds since SSIS writes to the table directly.
* **Dashboard.** Shows room utilization, how the meetings went and the sectors drawing the most interest, sector
  demand against supply (where to recruit more presenters), who would leave without a single meeting, and how many
  more meetings still fit.
* **Auto-scheduler** (`/reservations/auto`). Proposes the fullest schedule the free rooms allow. It runs one hour at a
  time: the free investors and presenters form a bipartite graph, and Kuhn's augmenting-path algorithm finds a
  maximum matching, capped at the number of free rooms. Investors with the fewest meetings are served first, so
  meetings spread fairly. You review and untick before anything is booked, and booking re-checks every meeting.
* **"Why can't they meet?"** When booking, every presenter in the sector who can't make any hour gets a sentence
  saying why: they already meet this investor, their hours never overlap the investor's for long enough, no room has
  a slot open while both are available, or one of them is booked at every hour that would work. It reuses
  `MeetingRules`, so each presenter in the sector is either offered or explained, never both.
* **Calendar invites and WhatsApp.** Every confirmed meeting has an "Add to calendar" file (iCalendar, times in UTC,
  for Outlook, Google Calendar or a phone), and each agenda downloads someone's whole day. A WhatsApp button opens a
  chat with the investor or the presenter with the confirmation already typed in. None of it needs an account, an
  API key or the internet to produce.
* **Sector icons.** Each sector has an icon, shown on the tiles, the directory and the sector list. A new sector picks
  one from its name ("Aviation" gets a plane, "Oil & Gas" a barrel) until someone chooses another in the picker.
* **Company logos, the way logo.dev serves them.** Type an investor's, presenter's or hotel's website and the editor
  finds its logo, then makes it a square picture of up to 800 pixels, centred on a transparent background and never
  stretched. It asks logo.dev first when you give it a free publishable key (`Icons:LogoDevToken`), then the website
  itself the way a browser would (the icons the home page links to, its web app manifest, `/apple-touch-icon.png`,
  `/favicon.ico`), keeping the sharpest picture that actually arrives, and finally Google's and DuckDuckGo's public
  favicon services. Those last two matter for sites that turn robots away: cibeg.com has no certificate for its bare
  domain and puts a bot check in front of www, so its own icons can't be read, but Google's service has them. Uploads
  are squared the same way, from PNG, JPEG, GIF, WebP, BMP or ICO files up to 2 MB (an ICO gives its largest
  picture); SVGs stay vectors. Icons show in the directory, on the hotels page, the schedule, the booking page, the
  lobby TV and the printable schedules, with initials when there isn't one. Hotels and companies that arrive without
  a form (the sample event, `ems-demo load`, imports) get theirs in the background: a few seconds after the app
  starts, then every quarter of an hour, a website without an icon is asked again only after a few hours. They're stored in the database, and icons nothing
  uses any more are deleted. Because the address comes from a form, fetching is locked down: public addresses only,
  every redirect and every connection checked (so internal or cloud-metadata addresses can't be reached), capped
  downloads, a size limit on decoded pictures, a time limit, and the image type taken from the bytes rather than the
  name.
* **Phone numbers checked country by country.** The mobile and phone fields pair a country, searchable by name or
  calling code and starting on the event's own, with the number as people there write it. Google's libphonenumber
  data (what Android uses) checks that the number can really be dialled. Mobiles and landlines are both fine (a
  company's switchboard is often what an organizer has), and a small icon next to every number says which it is:
  a phone for a mobile, a handset for a landline, nothing where the numbering plan can't tell (US numbers, say).
  WhatsApp confirmations are greyed out for a landline, with the reason. Each mistake says what's wrong and shows an
  example from that country. Typing a number that starts with + picks its country by itself. Numbers are kept with
  their country code (+201001234567) and shown the international way (+20 10 01234567) everywhere: the directory,
  the schedule, the report, invites and the printable schedules. Searching for "0100 555" or "100555" finds
  +201005550101.
* **Live updates.** A booking in one browser immediately updates every other open screen; the booking page keeps
  every choice that is still possible.
* **Schedule and room board** (`/reservations`). All meetings, with both companies' icons, search, outcomes,
  cancellation with a reason, and a per-room timeline of the day. A tile for each day of the event (with how many
  meetings it has) shows one day at a time; the Investors and Presenters pages have the same tiles, keeping the
  people free that day and only their hours on it.
* **Agendas.** Each participant's day: their windows, meetings, counterparts and venues.
* **CSV import in the app.** The SSIS file format, with a line-by-line preview (ready, already exists, invalid) before
  anything is written.
* **Sectors** (`/sectors`). Sector management with a market-balance column ("recruit presenters").
* **Exports.** CSV (protected against spreadsheet formula injection), a print-ready report, and SSRS PDF and Excel
  links.
* **Works on a phone.** Every page and dialog was checked at 360 and 390 px wide, in landscape and on a tablet: grids
  turn into cards, the report into labelled blocks, the room board keeps room names pinned while the hours scroll, and
  dialogs use the whole screen.
* **Polish.** A light theme by default and a dark one that each device remembers, a splash screen in EFG green while
  the app starts, forms that wait for you to fill a field in before judging it (and check everything on save),
  keyboard-reachable controls, and status
  shown with an icon and a label, never by colour alone. Chart colours come from a colour-blind-safe palette
  validated for both themes.
* **Operations.** `/health` endpoint, automatic migrations, an idempotent SQL deployment script
  ([`database/EMS.schema.sql`](database/EMS.schema.sql)), a Docker setup with a one-command server install (HTTPS
  included), and CI that tests on SQLite and on SQL Server 2022, starts the Docker stack, and builds the browser demo
  and opens it in Chromium.

## Architecture

```
 Ems.Web.Ui ──────────────► Ems.Application ──────────────► Ems.Domain
 Blazor + MudBlazor          use cases, validation,           entities, invariants, TimeRange,
 pages, dialogs, theme       Result<T>, live notifications    MeetingRules, MatchFinder, AutoScheduler
      ▲                             ▲
      ├── Ems.Web ─────────────► Ems.Infrastructure
      │   the app: Blazor           EF Core 10 context and mappings, migrations + rpt schema,
      │   Server, SQL Server        sample event, CSV readers, website icon finder
      │                             ▲
      └── Ems.Demo ─────────────────┘
          the live demo: Blazor WebAssembly, SQLite in the page
```

* **Two hosts, one app.** The pages live in `Ems.Web.Ui`, a Razor class library. `Ems.Web` hosts them with Blazor
  Server on SQL Server, and `Ems.Demo` hosts the very same library with Blazor WebAssembly on SQLite. The few things a
  browser does differently go through small seams: `IIconUrls`, `CalendarFiles` and `HostInfo` in the UI, and the
  application layer's own `ISsisInbox`, `IWebsiteIconFinder` and `IIconImageProcessor`.

* **The domain is plain C#.** Entities guard their own invariants; the scheduling rules and both algorithms are pure
  functions over `ParticipantAgenda`s and are unit-tested without a database.
* **Investors and presenters are one concept.** They share a `Participant` base, one generic service and one generic
  directory and editor. In the database each role keeps its own tables (`Investors` + `InvestorAvailability`,
  `Presenters` + `PresenterAvailability`), so a reservation's foreign keys can only point at the right role.
* **One unit of work per operation.** A Blazor Server circuit lives as long as the browser tab, so services create a
  short-lived `DbContext` from a factory instead of sharing a scoped one.
* **Expected failures are values.** Use cases return `Result`/`Result<T>` with a user-facing message; exceptions are
  left for bugs. FluentValidation rules are shared by the forms and the services.
* **Reporting reads a contract.** SSRS uses the `rpt.vw_MeetingSchedule` view and `rpt.usp_*` procedures, which the
  migrations create, not the tables.
* **Strict build.** Nullable references, analyzers at `latest-recommended`, code style enforced in the build,
  warnings as errors, central package management, and a pinned patched transitive dependency (a known CVE in a
  `SqlClient` dependency).

## Getting started

**Prerequisites:** the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and SQL Server. The default
connection string targets SQL Server LocalDB (`(localdb)\MSSQLLocalDB`); any other SQL Server works too (see below).

```bash
dotnet run --project src/Ems.Web --launch-profile http
```

Then open <http://localhost:5181>. On first start the app creates the `EMS` database through the EF Core migrations,
and in Development it fills it with the sample event.

To use another SQL Server, override the connection string, for example with a Docker container:

```bash
docker run -d --name ems-sql -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=Your_password1" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

```bash
dotnet run --project src/Ems.Web --launch-profile http --ConnectionStrings:Ems="Server=localhost,1433;Database=EMS;User Id=sa;Password=Your_password1;TrustServerCertificate=True"
```

| Setting | Default | Meaning |
|---|---|---|
| `ConnectionStrings:Ems` | LocalDB, database `EMS` | The EMS database |
| `Database:MigrateOnStartup` | `true` | Apply pending migrations when the app starts |
| `Database:SeedSampleData` | `true` in Development | Fill an empty database with the sample event |
| `Reporting:ReportServerUrl` | empty | e.g. `http://localhost/ReportServer`; embeds the deployed SSRS report on the Meeting report page |
| `Event:Date` | today | The event's first day, e.g. `2026-11-19`. New slots and hours start out on it, and so does the sample event when the database is first filled |
| `Event:TimeZone` | `Africa/Cairo` | The time zone the meeting times are in |
| `Event:CountryCode` | `20` | The calling code of the country numbers written without a + belong to: the phone fields start on it, and WhatsApp links add it to local numbers |
| `Event:Name` | EFG Holding investor meetings | What calendar invites call the event |
| `Icons:LogoDevToken` | empty | A logo.dev publishable key (`pk_…`). With one, logos come from logo.dev first; without, from the websites and public favicon services |
| `Ssis:WatchFolder` | `C:\EMS\Import\Hotels` on Windows, off elsewhere | The hotel package's SourceFolder as this server reaches it; the Hotels page drops CSV files there |
| `Ssis:ParticipantWatchFolder` | `C:\EMS\Import\Participants` on Windows, off elsewhere | The participant package's SourceFolder; the Investors and Presenters pages drop CSV files there |

Pulling logos needs the server to reach the internet: the companies' websites, `t1.gstatic.com` and
`icons.duckduckgo.com`, and `img.logo.dev` with a key. It goes through a proxy if `HTTPS_PROXY` is set (and honours
`NO_PROXY`).

For a DBA-run deployment instead of automatic migrations, run [`database/EMS.schema.sql`](database/EMS.schema.sql)
with SSMS or `sqlcmd -I`. It is idempotent.

### With Docker

Everything in one go, SQL Server included. The setup script asks for the database password (or makes up a strong
one), whether to start with the demo event, the port, the event's name, first day, time zone and calling code, and
optionally the SSIS folders, a logo.dev key and the SSRS address. It writes them to `.env`, then builds and starts
everything. Run it again any time: Enter keeps each setting.

On macOS or Linux:

```bash
./deploy/setup.sh
```

On Windows, in PowerShell, with Docker Desktop running:

```powershell
.\deploy\setup.ps1
```

`--defaults` (`-Defaults` on Windows) skips the questions; `docker compose up -d` alone works too, with the defaults
in [`.env.example`](.env.example). Then open <http://localhost:8080>. Compose starts SQL Server 2022 Express, the app,
and Caddy in front of it, and the data stays in Docker volumes until `docker compose down -v`.

The demo data can be swapped in and out from the host while it runs:

```bash
docker compose exec web ems-demo status
```

| Command | What it does |
|---|---|
| `ems-demo status` | What's in the database, whether a demo is saved, and the archives |
| `ems-demo clear` | Moves everything into an `archive_<date>_<time>` schema in the same database and leaves it empty for the real event, with the starter sectors. Starting the app no longer fills it with the sample event |
| `ems-demo load` | Fills an empty database with the saved demo (or the built-in sample event if none was saved), ids and icons included, then fetches any icons still missing. It refuses a database with data in it |
| `ems-demo save` | Makes what's in the database now the demo, for `load` to bring back (kept in a `demo` schema) |

The saved demo and the archives live inside the database, so they're in its volume and in every backup. Files dropped for SSIS go to two volumes, one for hotels and one for
investors and presenters; set `EMS_SSIS_INBOX` and `EMS_SSIS_PARTICIPANT_INBOX` to folders on the server that the
SSIS machine can reach (see [`bi/README.md`](bi/README.md)). Either folder must be writable by the app's user,
`app` (UID 1654) in the image.

### Hosting it on a server

Any x86-64 Linux server with 4 GB of memory will do. SQL Server only runs on x86-64 and needs at least 2 GB. On a
fresh Ubuntu or Debian server:

```bash
git clone https://github.com/karimawi/EMS.git && cd EMS
```

```bash
sudo ./deploy/install.sh events.example.com
```

Leave the domain out to serve plain HTTP on the server's address. The script installs Docker if it's missing, asks
the setup questions above with server answers suggested (ports 80 and 443; without a terminal it takes them all,
with a random database password), opens the ports, builds and starts everything, and prints the address. With a domain pointed at the server, Caddy gets a Let's Encrypt certificate and renews it by itself. To
update, `git pull` and run the script again: the data and the settings stay. CI builds the image and starts the whole
stack on every push.

The app has no sign-in (the brief doesn't ask for one), so anyone who has the address can change the data.

### The browser demo

The demo needs .NET's WebAssembly build tools, which is why it isn't part of `Ems.slnx`. Install them once:

```bash
dotnet workload install wasm-tools
```

Then run it the way you run the app, and open <http://localhost:5190>:

```bash
dotnet run --project src/Ems.Demo
```

`dotnet publish src/Ems.Demo -c Release -o artifacts/demo` builds the static site into `artifacts/demo/wwwroot`. Any
static host can serve it, as long as addresses that aren't files (like `/hotels`) get `index.html`.

To put it on Vercel, import the repository as a new project and keep the defaults. [`vercel.json`](vercel.json)
runs [`deploy/vercel/build.sh`](deploy/vercel/build.sh), which installs the .NET SDK and the WebAssembly tools on
Vercel's build machine and publishes the demo. Vercel then serves the result, with `index.html` for every page address
and long-lived caching for the fingerprinted files. Every push deploys it again. The free Hobby plan is enough, and a
static site never sleeps.

### Where the data lives

Everything the app keeps (hotels, rooms, slots, investors, presenters, meetings and the company icons) is in the
`EMS` database in SQL Server, on disk, so restarts don't lose anything.

* **Run directly**, it's in whichever SQL Server `ConnectionStrings:Ems` points at, LocalDB by default.
* **With Docker**, it's in the `db-data` volume on the host's disk. Restarting, rebuilding and updating all keep it;
  only `docker compose down -v` deletes it. Two small volumes hold the keys for form tokens (`web-keys`) and Caddy's
  certificates (`caddy-data`).
* **In the browser demo**, it's in your browser: in the page's memory while it's open, and a copy in IndexedDB between
  visits. **Reset demo**, or clearing the site's data, starts over from the sample event.

To take a backup, run `sudo ./deploy/backup.sh`. It saves `backups/EMS-<date and time>.bak`, which any SQL Server
can restore with `RESTORE DATABASE`.

The only things held in memory are caches. A website's icon, for one, is remembered for 30 minutes, so the preview
and the save only fetch it once.

## Tests

```bash
dotnet test
```

* **`Ems.Domain.Tests`** (99 tests) cover time ranges, availability merging, the meeting rules, the match finder and
  why presenters miss out (every presenter is either offered or explained), the auto-scheduler (including an
  augmenting-path case, room capacity and fairness), the travel check between hotels, ranges on different days, plus website addresses, image
  type detection, the icon rules and sector icons.
* **`Ems.Application.Tests`** (193 tests) run the real services against a database: the brief's Hilton/CIB/Oltob
  flow, double-booking attempts, a racing booking that loses on the concurrency stamp, the filtered unique index
  refusing a second booking, stale-form conflicts, case-insensitive unique names, deletes, CSV import, the
  dashboard, the whole icon life cycle (detect, upload, reset, replace, clean up, and fetching the ones that never
  went through a form), sector icon suggestions, the
  sentences explaining missed matches, calendar invites and WhatsApp links (UTC times, escaping, line folding,
  local and international numbers, none for a landline), hotel recommendations and travel warnings, the command palette's search, the
  lobby board, schedule sheets, meeting outcomes and the KPIs (on SQL Server, the SSRS procedures are checked against
  the dashboard), the SSIS dropzones (including taking a waiting file back out, and only ever from the folder itself) and ingestion histories, several event days (matching, booking, the
  auto-scheduler, travel warnings, invites dated by the meeting's day), moving meetings, email confirmations, phone
  numbers (valid and invalid numbers in several countries, mobiles told from landlines, international storage and
  display, searching by any part of a number), and on SQL Server the participant import procedure (merges, skips,
  every rejection reason, reruns), the day filters of the report procedures, and `ems-demo` (save, clear, then load
  bringing everything back with its ids; refusing to load over data; the sample event when no demo was saved).
* **`Ems.Infrastructure.Tests`** (54 tests) cover how icon links are found and ranked, which addresses count as
  public, the icon finder itself against a fake web (redirects, a redirect into a private network, oversized or fake
  images, manifests, inline icons, the www retry and caching), and that the starter sectors' icons match what their
  names suggest.

Each test gets a throwaway database of its own, SQLite in memory by default, so the suite runs anywhere in seconds
and leaves nothing behind. The app itself always uses SQL Server; only the browser demo runs on SQLite, set up the
same way as the tests. To run the same suite on SQL Server, through the real migrations:

```bash
EMS_TEST_SQLSERVER="Server=localhost,1433;User Id=sa;Password=Your_password1;TrustServerCertificate=True" dotnet test --project tests/Ems.Application.Tests
```

CI also publishes the browser demo and opens it in Chromium with
[`deploy/vercel/smoke-test.mjs`](deploy/vercel/smoke-test.mjs): the dashboard has to show the sample event without an
error on the page, then come back from the copy saved in the browser after a reload.

## Repository layout

```
src/
  Ems.Domain/            entities, value objects, scheduling rules and algorithms
  Ems.Application/       services, DTOs, validators, Result, calendar invites
  Ems.Infrastructure/    EF Core context and mappings, migrations, seed data, CSV reader
  Ems.Web.Ui/            Blazor pages, dialogs, shared components, theme and static files
                         (wwwroot/lib/html-to-image: html-to-image 1.11.13, MIT, for Save as image offline)
  Ems.Web/               the app: the Blazor Server host, icon and invite endpoints, the background icon job
  Ems.Demo/              the live demo: the Blazor WebAssembly host, SQLite in the page, browser stand-ins
tests/
  Ems.Domain.Tests/      pure unit tests
  Ems.Application.Tests/ service tests on SQLite or SQL Server
  Ems.Infrastructure.Tests/ icon finder tests, no network needed
bi/
  Ems.Reports/           SSRS report project (MeetingSchedule.rdl)
  Ems.HotelImport/       SSIS project (HotelImport.dtsx)
  Ems.ParticipantImport/ SSIS project (ParticipantImport.dtsx)
  sample-data/           CSV files for both packages and the in-app import
docs/
  EMS-Manual-Test-Cases.pdf  the manual test cases, traced to the brief
  manual-tests/          their HTML source
  screenshots/           the pictures in this file
database/EMS.schema.sql  idempotent deployment script generated from the migrations
Dockerfile               the app's image
docker-compose.yml       SQL Server, the app and Caddy together
vercel.json              how Vercel builds and serves the live demo
deploy/                  setup (bash and PowerShell), server install and backup scripts, the Caddy configuration,
                         and the demo's Vercel build script and smoke test
```

## Assumptions

* **Event days come from the slots.** The brief describes availability and slots as times of day; here each also
  has a day, and the event's days are the days the hotels have slots on. `Event:Date` is the first day new slots and
  hours start on (today if it's not set), and `Event:TimeZone` places every meeting in real time for invites. A
  database from before days existed gets the day its upgrade runs.
* **"More than one sector"** means any number of sectors, each with its own windows. At least one is required.
* **One meeting per investor–presenter pair.** A second pitch to the same investor adds nothing, so it is refused,
  and the rooms go to other pairs.
* **Times are whole minutes**, and the clock picker steps in quarter hours.
* **Some websites won't hand over an icon.** Sites behind bot protection (CIB's, for one) answer automated requests
  with a challenge page instead of the real one. We treat that as "no icon" and offer the upload, rather than try to
  get around the protection.
* **EFG's logo is used exactly as EFG publishes it**, with "Events" set next to it rather than worked into it.
* **SSRS and SSIS were authored without Windows tooling.** [`bi/README.md`](bi/README.md) explains how each was
  verified (the report was rendered by the RDL engine against real data) and what to expect when you open them in
  Visual Studio.

## Names, logos and trademarks

This is a personal project: an interview assessment for EFG Holding, published with EFG Holding's permission. It
isn't an official EFG Holding product, and EFG Holding hasn't reviewed or endorsed it.

All names, logos and trademarks belong to their owners, EFG Holding's included. The hotels, banks and companies in the
sample event (Hilton, Four Seasons, The Ritz-Carlton, CIB, Talabat and the others) are real businesses, named only so
the sample event looks like a real one. None of them is connected with this project or endorses it, and the meetings
booked between them are made up. The code doesn't include their logos: the app fetches them from each company's
website, or a public favicon service, while it runs, and the screenshots show them as they were fetched.
