# EventHub: Event Management & Registration Platform

Organizations sign up, create events, design a public landing page without code, build their own registration form, set ticket categories, publish a readable public link, and manage participants from a dashboard. All registrations are free.

---

## Tech stack and why

| Layer | Choice | Why |
|---|---|---|
| Backend | **ASP.NET Core 8** (MVC + Web API) | LTS, fast, built-in auth, DI and validation. |
| UI | **Razor views, Bootstrap 5, jQuery, plain JS** | Server-rendered pages for forms and dashboards; jQuery screens for the interactive builders. No front-end build step. |
| Data access | **Dapper** (most repositories) and **ADO.NET** (`DashboardRepository`) | Thin, explicit SQL with very little overhead. Both styles are shown on purpose. |
| Database | **SQL Server** with **stored procedures** for every insert, update and delete | Relational data (organizations → events → tickets → registrations) needs foreign keys and transactions. Procedures keep the rules (seat limits, ownership checks) next to the data and run them inside one locked transaction. |
| Auth | Cookie auth (Web) + **JWT** (API) | The Web project issues a short-lived JWT at login so the browser can call the API for the builder screens. |
| Email | SMTP (`System.Net.Mail`), e.g. **Mailtrap sandbox** | No extra package; any provider works. |
| File storage | Local disk: public images in `wwwroot/uploads/`, participant files in `App_Data/registration-files/` (not public) | Simple for a demo; easy to swap for S3/Cloudinary later (one class: `FileStorageService`). |
| Drag-and-drop | **SortableJS** (CDN) | Small, no dependencies, works with plain JS. |

### Solution layout

```
EventPlatform.sln
├── src/
│   ├── EventPlatform.Models     Entities, DTOs, constants, exceptions (no dependencies)
│   ├── EventPlatform.Data       Repositories: Dapper + ADO.NET, stored procedure calls only
│   ├── EventPlatform.Services   Business rules, validation, auth, email, JWT, CSV export
│   ├── EventPlatform.Api        REST API: builders (JWT) + public event/registration endpoints
│   └── EventPlatform.Web        MVC UI: auth, dashboards, wizard, public pages, admin panel
├── tests/EventPlatform.Tests    xUnit tests for validation, slugs, password hashing, seat logic
└── database/                    01_create_database → 02_tables → 03_stored_procedures → 04_seed_data
```

Request flow: `Controller → Service (rules + validation) → Repository → Stored procedure`.

Which screens use which project:

| Screen | Served by | Data from |
|---|---|---|
| Sign up, login, dashboards, event details (wizard step 1), publish, participants, CSV, admin | Web (MVC) | Services directly |
| Landing page builder, form builder, ticket categories (wizard steps 2-4) | Web page + jQuery | **API** (JWT) |
| Public event page `/event/{slug}` and registration | Web page + jQuery | **API** (anonymous); file uploads go to the Web project |
| Confirmation / ticket page | Web (MVC) | Services directly |

---

## Run it locally

**Needs:** .NET 8 SDK, SQL Server 2016 or newer (Express or LocalDB is fine), Visual Studio 2022 or the `dotnet` CLI.

1. **Database.** Run the scripts in `database/` in order (SSMS or Azure Data Studio), each one without errors:
   `01_create_database.sql`, `02_tables.sql`, `03_stored_procedures.sql`, `04_seed_data.sql`.
   They create and fill a database named **EventPlatForm**. All scripts can be run again safely (existing data is kept), which is also how you upgrade an older copy of the database.
2. **Secrets.** Copy `.env.example` to `.env` in the repo root and fill in:
   - `ConnectionStrings__DefaultConnection`. For LocalDB use `Server=(localdb)\MSSQLLocalDB;Database=EventPlatForm;Trusted_Connection=True;TrustServerCertificate=True;`. The `Database=` name must match the database created in step 1.
   - `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`: the key is any random string of 32 or more characters. Web and API read the same `.env`, so the values always match.
   - `Smtp__*`: Mailtrap sandbox credentials, or leave `Smtp__Host` empty to only log emails.
3. **Run both projects.** The landing page, registration form and tickets get their data from the API, so they do not work if only Web is running.
   - Visual Studio 2022 17.11 or newer: pick the **Web + Api** launch profile (from `EventPlatform.slnLaunch`) next to the Start button. If it is not listed, enable *Multi-project launch profiles* in Tools > Options > Preview Features.
   - Older Visual Studio: right-click the solution, choose *Configure Startup Projects*, select *Multiple*, and start **EventPlatform.Web** and **EventPlatform.Api**.
   - CLI: in two terminals run `dotnet run --project src/EventPlatform.Api` and `dotnet run --project src/EventPlatform.Web`.
4. Open **https://localhost:7001**. The API runs at https://localhost:7002 (Swagger at `/swagger`).
5. Tests: `dotnet test`.

If you change the ports, update `ApiSettings:BaseUrl` (Web `appsettings.json`) and `Cors:AllowedOrigins` (Api `appsettings.json`).

### JWT key (same name everywhere)

The signing key is called `Key` inside the `Jwt` section. In `.env` the same setting is written `Jwt__Key`.

| File | Setting |
|---|---|
| `.env` | `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpiryMinutes` |
| `src/EventPlatform.Web/appsettings.json` | `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` |
| `src/EventPlatform.Api/appsettings.json` | same as Web |
| `Program.cs` (Web and Api) | reads the `Jwt` section |

Values in `.env` override `appsettings.json`. Web creates the token and Api checks it, so the key, issuer and audience must match. The key in `appsettings.json` is for local development only; use your own value in `.env` for any real deployment.

### Test credentials (created by `04_seed_data.sql`)

| Role | Email | Password |
|---|---|---|
| Organization 1 | `demo@techclub.local` | `Demo@123` |
| Organization 2 (to test data isolation) | `events@greenvalley.local` | `Demo@123` |
| Platform admin (at `/Admin/Login`) | `admin@eventhub.local` | `Admin@123` |

### Dummy data created by `04_seed_data.sql`

| Organization | Event (public link) | State |
|---|---|---|
| Demo Tech Club | TechFest 2027 (`/event/techfest-2027`) | Published, 3 ticket categories, 2 custom form fields, 6 registrations |
| Demo Tech Club | Cloud Computing Workshop (`/event/cloud-workshop-2027`) | Published, 1 registration |
| Demo Tech Club | Intro to AI Webinar (`/event/ai-webinar-2027`) | Published, online, 2 registrations |
| Demo Tech Club | Startup Founders Meetup (`/event/startup-meetup-2027`) | Published |
| Demo Tech Club | UI/UX Design Seminar (`/event/design-seminar-2027`) | Draft (not public) |
| Demo Tech Club | Code Sprint 2026 (`/event/code-sprint-2026`) | Already happened, 3 registrations (shows in "past events") |
| Green Valley Foundation | Tree Plantation Drive (`/event/tree-plantation-2027`) | Published, 1 registration |
| Green Valley Foundation | Free Health Check-up Camp (`/event/health-camp-2027`) | Published |

There are also 13 sample participants (`EP-SEED0001` to `EP-SEED0013`), so the dashboards, search, charts and CSV export have data from the start. Dates are relative to the day the script runs.

### Quick walkthrough (about 10 minutes)

1. Open `/event/techfest-2027` without logging in and register. You get a registration ID, a QR ticket and a confirmation email (or a log line if SMTP is empty).
2. Log in as the organization. The dashboard shows totals, upcoming events and recent registrations.
3. Click **Create event** and go through the five steps:
   1. **Details**: name, date, time, online/offline, banner, logo, extra photos, promo video.
   2. **Landing page**: pick a template, colors and font; add, hide and drag sections; preview on desktop, tablet and phone.
   3. **Registration form**: add questions (including a *File upload* field), mark them required, drag to reorder, test validation in the preview.
   4. **Tickets**: add categories with seat counts.
   5. **Publish**: edit the link, publish, open the public page.
4. Register on the new event, then open **Manage**: stats, chart, search and filters, participant details (with the uploaded file), CSV export, close registrations, unpublish, cancel.
5. Sign up a second organization and try to open the first one's event URL (`/Events/Manage/{id}`). It returns 404, because data is isolated per organization.
6. Log in at `/Admin/Login` to deactivate organizations or take down events.

### If something does not work
- **Pages load but the landing page, form or tickets do not**: they depend on the API project, so make sure **both** Web and Api are running, and that the database name in `.env` is the one the scripts created (`EventPlatForm`).
- **The builder or public page shows "Cannot reach the server"**: the API project is not running, or its port differs from `ApiSettings:BaseUrl`.
- **Login fails or pages show a database error**: check the connection string in `.env`, and that all four scripts ran in order without errors.
- **No email arrives**: check the `Smtp__*` values in `.env`; with `Smtp__Host` empty the email is only written to the log.
- **Drag handles do nothing**: SortableJS loads from a CDN, so an internet connection is needed (the up/down buttons work offline).

---

## Database schema

```mermaid
erDiagram
    Organizations ||--o{ Events : owns
    EventCategories ||--o{ Events : classifies
    Events ||--|| LandingPages : has
    Events ||--o{ LandingSections : has
    Events ||--o{ EventImages : has
    Events ||--o{ FormFields : has
    Events ||--o{ TicketCategories : has
    Events ||--o{ Registrations : receives
    TicketCategories ||--o{ Registrations : "chosen in"
    Registrations ||--o{ RegistrationAnswers : has
    FormFields ||--o{ RegistrationAnswers : answers

    Organizations {
        int OrganizationId PK
        nvarchar Name
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar LogoUrl
        bit IsActive
    }
    Events {
        int EventId PK
        int OrganizationId FK
        int CategoryId FK
        nvarchar Slug UK
        date EventDate
        time StartTime
        time EndTime
        nvarchar Mode
        int MaxRegistrations
        datetime2 RegistrationStart
        datetime2 RegistrationEnd
        nvarchar Status
        bit RegistrationsClosed
        bit IsTakenDown
        bit IsDeleted
    }
    LandingPages {
        int EventId PK
        nvarchar TemplateKey
        nvarchar HeroHeading
        nvarchar HighlightsJson
        char PrimaryColor
        nvarchar FontFamily
    }
    EventImages {
        int ImageId PK
        int EventId FK
        nvarchar ImageUrl
        int SortOrder
    }
    LandingSections {
        int SectionId PK
        int EventId FK
        nvarchar SectionType
        nvarchar Title
        bit IsVisible
        int SortOrder
        nvarchar ContentJson
    }
    FormFields {
        int FormFieldId PK
        int EventId FK
        nvarchar SystemKey
        nvarchar Label
        nvarchar FieldType
        bit IsRequired
        nvarchar OptionsJson
        int SortOrder
        bit IsDeleted
    }
    TicketCategories {
        int TicketCategoryId PK
        int EventId FK
        nvarchar Name
        int Quantity
        int SortOrder
        bit IsDeleted
    }
    Registrations {
        int RegistrationId PK
        nvarchar RegistrationCode UK
        int EventId FK
        int TicketCategoryId FK
        nvarchar FullName
        nvarchar Email
        nvarchar Phone
        datetime2 RegisteredOn
    }
    RegistrationAnswers {
        int AnswerId PK
        int RegistrationId FK
        int FormFieldId FK
        nvarchar FieldLabel
        nvarchar AnswerValue
    }
    PlatformAdmins {
        int AdminId PK
        nvarchar Email UK
        nvarchar PasswordHash
    }
```

Design notes:
- **Dynamic form answers** are stored one row per answer (`RegistrationAnswers`), not as one JSON blob, so they can be queried and exported. `FieldLabel` is copied when the answer is saved, so old answers still make sense after a field is renamed or removed.
- **Full name, email and phone** are built-in fields stored as columns on `Registrations`, because every form needs them for search, duplicate checks and the confirmation email.
- **Removed form fields and ticket categories are soft-deleted**, so existing registrations keep their references.
- **Landing sections** are rows (ordered, show/hide). Their content differs per type (schedule items, speakers, FAQs...), so it is stored as validated JSON (`ISJSON` check constraint).
- `UQ_Registrations_EventEmail` blocks a second registration with the same email for the same event.
- `EventStartAt` and `EventEndAt` are computed columns used for the upcoming/past lists and the registration cut-off.

---

## Security

- **Passwords** are hashed with PBKDF2-SHA256 (100,000 iterations, random salt), compared in constant time.
- **Organizations only see their own data, enforced on the server.** The organization id comes only from the signed cookie or JWT, never from the request. Every stored procedure that reads or changes an event checks `OrganizationId`. Another organization's event returns 404.
- **Validation on both sides.** Client: unobtrusive validation and JS rules. Server: DataAnnotations, the service layer (`EventService.Validate`, `BuilderService`, `FormAnswerValidator`) and database constraints. Seat limits and date windows are checked again inside `usp_Registration_Insert` with the event row locked, so the last seat cannot be sold twice.
- **XSS:** Razor encodes all output. The JS renderer escapes every value and only allows `http(s)` links and our own `/uploads/` files, and the server checks links inside section content too.
- **CSRF:** every MVC POST needs an anti-forgery token. API calls use a Bearer token, not cookies.
- **Uploads:** extension, size and file signature are checked, files get random names, and the folder name is never taken from user input. Images (2 MB) go to `wwwroot/uploads`.
- **Participant files** (the "File upload" form field: PDF, Word, JPG or PNG, max 5 MB) are stored **outside** `wwwroot`, in `App_Data/registration-files/e{eventId}/`, so they have no public URL. Only the event's organization can download them, through `Events/ParticipantFile` (ownership checked). The stored key contains the event id, and the API rejects a key that belongs to another event. Public uploads are rate-limited (20 per minute per IP).
- **Other:** CSV formula-injection guard, rate limit on public registrations (10 per minute per IP), no open redirect on login, secrets only in `.env` (git-ignored).

---

## Features

### Completed
1. **Organization sign-up and login**: name, email, phone, password, logo, description; logout; one dashboard per organization; server-side isolation.
2. **Organization dashboard**: welcome banner, icon stat cards, seat-fill progress for each upcoming event; total, active and registration counts; upcoming and past events; recent registrations; quick create button.
3. **Event creation**: name, description, category, date, start and end time, online or offline (venue or meeting link), organizer and contact details, banner, logo, up to 10 extra event photos (shown in a Photos section), promo video link.
4. **Landing page builder**: two templates (Classic, Modern); heading, tagline, highlights and banner; sections About, Schedule, Speakers/Guests, Sponsors, Venue, FAQs, Contact, Gallery and Custom; add, remove, hide and reorder (drag-and-drop or up/down buttons); image uploads; accent, background and text colors; six fonts; full-screen preview of unsaved changes with desktop, tablet and phone widths.
5. **Registration form builder**: built-in name, email and phone fields; one-click common questions; custom fields of ten types (short text, long text, email, phone, number, dropdown, radio, checkbox, date, file upload); drag-and-drop ordering; required or optional; options for choice fields; min/max length and min/max value rules; live preview with a "test validation" button; the form appears on the public page automatically.
6. **Ticket categories and capacity**: multiple categories with seat counts (drag-and-drop ordering), an event-wide maximum, registration open and close dates, remaining seats shown publicly, and automatic stop when full, closed or past the end date.
7. **Publishing**: readable unique slug (`/event/techfest-2027`, editable), publish, unpublish, close or reopen registrations, cancel.
8. **Participant registration**: all answers saved, unique registration ID (`EP-XXXXXXXX`), chosen ticket stored, confirmation page, confirmation email, ticket with QR code (download PNG or print to PDF).
9. **Event management dashboard**: totals, per-category progress, seats remaining, registrations-over-time chart; participant list with search (name, email, phone), filters (ticket, date range), details modal (with download links for uploaded files) and CSV export (includes dynamic fields and file links); edit, publish/unpublish, close, cancel and delete actions.
10. **Admin panel (bonus)**: separate login, platform totals, all organizations (activate or deactivate), all events (take down or restore).
11. **UI/UX**: responsive Bootstrap layout, five-step event wizard, loading spinners, empty states and clear error messages.

**Bonus items done:** admin panel, drag-and-drop builders, file-upload form field, multiple event images, QR tickets, two templates, registrations chart, promo video embed, min/max validation rules, unit tests.

### Skipped / not done
- Paging in the participant table (fine for a few thousand rows).
- Live deployment.

### Known issues / limitations
- If an organization is deactivated while logged in, its current session works until it expires (at most 8 hours). New logins are blocked and its public pages are hidden immediately.
- If SMTP is not configured, the email is only logged; registration still succeeds.
- Uploaded images that are replaced, and participant files uploaded on a form that was never submitted, are not deleted from disk.
- Drag-and-drop uses SortableJS from a CDN. Without internet the up/down buttons still work.

---

## Assumptions

- Every event is a **single-day** event (one date, start time and end time). All dates and times are the server's local time (IST).
- Registrations are free, and **one registration equals one seat**. One email can register only once per event.
- If no registration end date is set, registrations close when the event ends. If no start date is set, they open when the event is published.
- The online meeting link is shown only after registration (confirmation page and email), not on the public page.
- Changing a published event's link breaks links that were already shared (the UI warns about this).
- Deleting an event is a soft delete, so registrations stay in the database.
- A cancelled event's public page stays visible with a "cancelled" notice so registered people are informed.

---

## Where is each module in the code?

| Assignment module | Screens / views (`src/EventPlatform.Web`) | Controller | Service | Repository | Main stored procedures |
|---|---|---|---|---|---|
| 1 Organization sign-up and login | `Views/Account/*` | `AccountController` | `AuthService`, `TokenService`, `PasswordHasher` | `OrganizationRepository` | `usp_Organization_Insert`, `usp_Organization_GetByEmail` |
| 2 Organization dashboard | `Views/Dashboard/Index`, `Views/Events/Index` | `DashboardController`, `EventsController` | `DashboardService` | `DashboardRepository` (ADO.NET) | `usp_Dashboard_GetOrganizationSummary`, `usp_Event_GetByOrganization` |
| 3 Event creation | `Views/Events/EventForm` | `EventsController` (Create, Edit) | `EventService` | `EventRepository` | `usp_Event_Insert`, `usp_Event_Update`, `usp_EventImage_*` |
| 4 Landing page builder | `Views/Events/Landing`, `Preview`; `js/landing-builder.js`, `js/landing-renderer.js` | API `LandingPagesController` | `BuilderService` | `BuilderRepository` | `usp_Landing_Get`, `usp_Landing_Save` |
| 5 Dynamic form builder | `Views/Events/Form`; `js/form-builder.js` | API `FormFieldsController` | `BuilderService`, `FormAnswerValidator` | `BuilderRepository` | `usp_FormField_GetByEvent`, `usp_FormField_SaveAll` |
| 6 Ticket categories and capacity | `Views/Events/Tickets`; `js/ticket-editor.js` | API `TicketCategoriesController` | `BuilderService`, `RegistrationStateCalculator` | `BuilderRepository` | `usp_TicketCategory_GetByEvent`, `usp_TicketCategory_SaveAll` |
| 7 Publishing and public link | `Views/Events/Publish`, `Views/PublicEvent/Show`; `js/public-event.js` | `EventsController`, `PublicEventController` | `EventService`, `SlugHelper` | `EventRepository` | `usp_Event_ChangeStatus`, `usp_Event_UpdateSlug`, `usp_Event_GetPageData` |
| 8 Participant registration | `Views/PublicEvent/Confirmation` | API `PublicEventsController`, `PublicEventController` | `RegistrationService`, `SmtpEmailSender` | `RegistrationRepository` | `usp_Registration_Insert`, `usp_Registration_GetByCode` |
| 9 Event dashboard | `Views/Events/Manage`, `_ParticipantDetails` | `EventsController` (Manage, Participant, ExportCsv, ParticipantFile) | `RegistrationService`, `EventService` | `RegistrationRepository` | `usp_Event_GetStats`, `usp_Registration_Search`, `usp_Registration_GetDetails`, `usp_Registration_GetAnswersByEvent` |
| 10 Admin panel (bonus) | `Views/Admin/*` | `AdminController` | `AdminService` | `OrganizationRepository`, `EventRepository` | `usp_Admin_GetOverview`, `usp_Organization_SetActive`, `usp_Event_SetTakenDown` |
| 11 UI/UX | `Views/Shared/*`, `wwwroot/css/*` | all | n/a | n/a | n/a |

### Key flows

**Registration (the most important flow).**
1. The browser loads `/event/{slug}`; `public-event.js` calls `GET /api/public/events/{slug}`.
2. `landing-renderer.js` draws the landing page and the dynamic form from that JSON.
3. For a *File upload* field, the file is posted to the Web endpoint `/event/{slug}/upload` and a key comes back.
4. On submit, the browser validates the form, then calls `POST /api/public/events/{slug}/registrations`.
5. `RegistrationService` checks that the event is open and re-validates every answer on the server (`FormAnswerValidator`).
6. `usp_Registration_Insert` locks the event and ticket rows, checks seats, dates and duplicate email, saves the registration and the answers in one transaction, and returns the registration ID.
7. The confirmation email is sent, and the browser goes to `/event/{slug}/registered/{code}` (ticket with QR code).

**Login and API token.** `AccountController` checks the password, signs in with a cookie, and also creates a JWT stored in the cookie claims. The layout passes the token to JavaScript (`window.EP_CONFIG`) so the builders can call the API with `Authorization: Bearer`. Both the cookie and the token expire after 8 hours.

**Organization isolation.** The organization id is never read from a form or URL. It comes from the signed cookie (Web) or the JWT (API), and every stored procedure filters by it. Opening another organization's event gives 404.

**Errors.** Stored procedures raise `THROW` (50404 = not found, 50000-59999 = business rule such as "sold out"). `RepositoryBase` turns these into `NotFoundException` or `BusinessException`, and the exception filters show them as a 404 page, a form message, or an API `400 { message, fieldErrors }`.

### Stored procedures

| Area | Procedures |
|---|---|
| Organizations | `usp_Organization_Insert`, `usp_Organization_GetByEmail`, `usp_Organization_GetById`, `usp_Organization_SetActive` |
| Admin | `usp_Admin_GetByEmail`, `usp_Admin_GetOverview` |
| Events | `usp_EventCategory_GetAll`, `usp_Event_SlugExists`, `usp_Event_Insert`, `usp_Event_Update`, `usp_Event_UpdateSlug`, `usp_Event_GetByIdForOrganization`, `usp_Event_GetByOrganization`, `usp_Event_ChangeStatus`, `usp_Event_Delete`, `usp_Event_SetTakenDown`, `usp_Event_GetPageData`, `usp_Event_GetStats` |
| Event photos | `usp_EventImage_GetByEvent`, `usp_EventImage_Add`, `usp_EventImage_Delete` |
| Builders | `usp_Landing_Get`, `usp_Landing_Save`, `usp_FormField_GetByEvent`, `usp_FormField_SaveAll`, `usp_TicketCategory_GetByEvent`, `usp_TicketCategory_SaveAll` |
| Registrations | `usp_Registration_Insert`, `usp_Registration_Search`, `usp_Registration_GetDetails`, `usp_Registration_GetAnswersByEvent`, `usp_Registration_GetByCode` |
| Dashboard | `usp_Dashboard_GetOrganizationSummary` |

Every insert, update and delete goes through one of these procedures; the application has no inline write SQL.

### Configuration

| Setting | Where | Meaning |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `.env` | SQL Server connection |
| `Jwt__Key` | `.env` | Signing key for API tokens (32+ characters, same for Web and Api) |
| `Smtp__*` | `.env` | Email server; empty host means emails are only logged |
| `ApiSettings:BaseUrl` | Web `appsettings.json` | Where the browser finds the API |
| `Cors:AllowedOrigins` | Api `appsettings.json` | The Web address allowed to call the API |

Default ports: Web 7001 (https) / 5001 (http), Api 7002 (https) / 5002 (http).

---

## API data (sample requests and responses)

Ready-to-run requests are in `src/EventPlatform.Api/api-samples.http` (open it in Visual Studio or VS Code with a REST client). Swagger is at `https://localhost:7002/swagger`. The ids below are examples; use the ids returned by your database.

**`GET /api/public/events/{slug}`** returns everything the public page needs:

```json
{
  "event": { "eventId": 1, "title": "TechFest 2027", "slug": "techfest-2027", "eventDate": "2027-01-09T00:00:00", "startTime": "09:00:00", "endTime": "21:00:00", "mode": "Offline", "venueName": "Main Auditorium", "status": "Published" },
  "landing": { "templateKey": "classic", "heroSubheading": "Code. Create. Compete.", "highlights": ["Free meals and swag"], "primaryColor": "#4f46e5", "sections": [ { "sectionType": "About", "title": "About the Event", "isVisible": true, "content": { "text": "A 12-hour hackathon." } } ] },
  "formFields": [ { "formFieldId": 1, "systemKey": "FullName", "label": "Full Name", "fieldType": "ShortText", "isRequired": true, "options": [] } ],
  "ticketCategories": [ { "ticketCategoryId": 1, "name": "General", "quantity": 150, "sold": 2, "remaining": 148 } ],
  "images": [],
  "registration": { "isOpen": true, "message": "Registrations are open", "seatsRemaining": 194 }
}
```

**`POST /api/public/events/{slug}/registrations`**

```json
{
  "ticketCategoryId": 1,
  "answers": [
    { "formFieldId": 1, "value": "Riya Kapoor" },
    { "formFieldId": 2, "value": "riya.kapoor@example.com" },
    { "formFieldId": 3, "value": "9810022001" }
  ]
}
```

Success:

```json
{ "registrationCode": "EP-7K2M9QXA" }
```

Validation error (400):

```json
{ "message": "Please fix the highlighted fields.", "fieldErrors": { "2": "Email Address must be a valid email address." } }
```

**`PUT /api/events/{id}/ticket-categories`** (needs `Authorization: Bearer <token>`; `ticketCategoryId` 0 creates a new one)

```json
[
  { "ticketCategoryId": 1, "name": "General", "description": "General admission", "quantity": 150, "sortOrder": 1 },
  { "ticketCategoryId": 0, "name": "Early Bird", "description": "First 20 seats", "quantity": 20, "sortOrder": 2 }
]
```

To get a token for testing, log in on the Web site, open a builder page and type `EP_CONFIG.token` in the browser console.

---

## API reference

| Method | Route | Auth | Purpose |
|---|---|---|---|
| GET | `/api/public/events/{slug}` | none | Landing page, form, tickets, seats left |
| POST | `/api/public/events/{slug}/registrations` | none (rate-limited) | Register a participant |
| GET/PUT | `/api/events/{id}/landing` | JWT | Load or save the landing page |
| GET | `/api/events/{id}/landing/preview` | JWT | Page data for drafts |
| GET/PUT | `/api/events/{id}/form-fields` | JWT | Load or save the registration form |
| GET/PUT | `/api/events/{id}/ticket-categories` | JWT | Load or save ticket categories |

Errors use one shape: `400 { message, fieldErrors }`, `404 { message }`.

Two file endpoints live in the **Web** project because files are stored on its disk:

| Method | Route | Auth | Purpose |
|---|---|---|---|
| POST | `/event/{slug}/upload` | anti-forgery token, rate-limited | Upload a file for a *File upload* form field; returns a key sent with the registration |
| GET | `/Events/ParticipantFile/{id}?registrationId=&fieldId=` | organization cookie | Download a participant's file (owner only) |
