# Dot & Dapper — Barbershop Booking System · Build Plan

A portfolio project for junior frontend / full-stack applications.
Fictional barbershop in Malmö. Design reference: `mockup-v1.html` in this folder (v4: pinstripe-wallpaper hero, spinning barber-pole dividers, EN/SV switch).

---

## 1. Goal

Show employers one **public, working, full-stack app** with clean code:

- **React + TypeScript** frontend, built from the mockup's design
- **C# / ASP.NET Core** API with **SQL Server + Entity Framework Core**, matching the CV
- A real problem solved properly: **booking time slots without double bookings**
- Tests, CI and a live deployment, plus a README that explains the decisions

## 2. Scope

### In the first version (MVP)
| Area | What it does |
|---|---|
| Home page | Hero, menu board, barbers, opening hours. Data comes from the API, not hard-coded |
| Booking flow | 1. Service → 2. Barber (or **"Any barber"**) → 3. Day + time → 4. Details (name, phone, optional email) → 5. Confirmed ticket |
| Availability | Only real free times are shown, based on opening hours, each barber's working hours, the service length and existing bookings |
| No double bookings | Guaranteed by the database. Two people clicking the same slot at the same moment: one wins, the other gets "Just taken, pick another time" |
| Manage booking | The confirmation page and a private link (`/booking/{code}`) let the customer view or cancel, up to 24 h before |
| Languages | EN / SV switch. The choice is remembered, and dates/times are formatted per language |
| Responsive + accessible | Mobile-first booking flow, keyboard friendly, reduced-motion support |

### Not now
- Staff / admin dashboard. Barbers, services and hours are **seeded data**
- Customer accounts and login (guest booking only)
- Online payment (pay in shop)
- SMS reminders

### Stretch goals, if time allows
- Confirmation email with an `.ics` calendar file (Resend or SendGrid free tier)
- A simple read-only "today's bookings" page per barber, behind a password
- Playwright end-to-end test of the full booking flow

## 3. Tech stack

| Layer | Choice | Why |
|---|---|---|
| Frontend | Vite + React + TypeScript | Standard junior job-ad stack |
| Routing / data | React Router, TanStack Query | Clean loading, error and caching states |
| Forms | React Hook Form + Zod | Typed validation (Swedish phone numbers etc.) |
| i18n | react-i18next | Same key structure as the mockup (`nav.services`, `step.time` …) |
| Styling | Plain CSS with design tokens (CSS variables) + CSS Modules | The retro look is custom; Tailwind would fight it |
| Backend | ASP.NET Core Web API (.NET 10 LTS), minimal APIs | Matches CV |
| Database | SQL Server + EF Core migrations | Matches CV. Docker locally, Azure SQL (free offer) in production |
| Tests | xUnit + WebApplicationFactory + Testcontainers (API); Vitest + Testing Library (UI) | Real database in tests, not mocks |
| CI | GitHub Actions | Build and test both apps on every push |
| Hosting | Frontend: Netlify or Vercel. API: Azure App Service (free F1). DB: Azure SQL free | Free, and uses the AZ-900 knowledge |

## 4. Repository layout

```
dot-and-dapper/
├─ client/                     React app
│  ├─ src/
│  │  ├─ api/                  typed fetch client + TanStack Query hooks
│  │  ├─ features/booking/     ServiceStep, BarberStep, TimeStep, DetailsStep, Ticket
│  │  ├─ features/home/        Hero, MenuBoard, Barbers, Hours
│  │  ├─ components/           Button, PoleDivider, Ticket, Chip …
│  │  ├─ i18n/                 en.json, sv.json
│  │  └─ styles/tokens.css     colours, fonts, shadows from the mockup
│  └─ tests/
├─ api/
│  ├─ src/DotDapper.Api/       endpoints, services, EF Core, migrations
│  └─ tests/DotDapper.Api.Tests/
├─ .github/workflows/ci.yml
├─ docker-compose.yml          SQL Server for local dev
└─ README.md                   screenshots, live link, architecture, decisions
```

## 5. Data model

```
Barber        Id, Name, Initial, Color, TaglineEn, TaglineSv, IsActive
Service       Id, NameEn, NameSv, DescEn, DescSv, DurationMin, PriceSek, SortOrder
BarberService BarberId, ServiceId                  (who can do what)
WorkingHours  BarberId, DayOfWeek, Start, End      (local shop time)
TimeOff       BarberId, StartUtc, EndUtc, Reason   (seeded / future dashboard)
Booking       Id, PublicCode, BarberId, ServiceId, StartUtc, EndUtc,
              CustomerName, Phone, Email?, Language, Status (Confirmed/Cancelled),
              CreatedUtc, CancelTokenHash
BookingSlot   BookingId?, TimeOffId?, BarberId, SlotStartUtc    UNIQUE (BarberId, SlotStartUtc)
              (one of BookingId / TimeOffId is set: time off claims slots too, since milestone 10)
```

### How double bookings are prevented (the interview story)
Time is split into **15-minute slots**. A 50-minute skin fade at 14:30 takes 4 slots (14:30, 14:45, 15:00, 15:15).
Creating a booking inserts the `Booking` plus its `BookingSlot` rows in **one transaction**.
The **unique index on (BarberId, SlotStartUtc)** means the database itself rejects any overlap, even under race conditions. The API turns that error into `409 Conflict`.
Cancelling deletes the slot rows, so the time becomes free again.

### Time zones
Everything is stored in **UTC**. Opening hours are in **Europe/Stockholm** local time and converted with `TimeZoneInfo`, so summer/winter time changes are handled (tested on the last Sunday of March and of October).

## 6. API

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/shop` | Name, time zone, opening hours (added in milestone 2 for the home page) |
| GET | `/api/services?lang=sv` | Menu |
| GET | `/api/barbers?serviceId=` | Barbers who can do the service + next free time |
| GET | `/api/availability?serviceId=&barberId=&date=` | Free start times for one day (`barberId` optional = any barber) |
| GET | `/api/availability/days?serviceId=&barberId=&from=&to=` | Which days have any free time (to grey out days) |
| POST | `/api/bookings` | Create → `201` with code + manage token, or `409` if taken, `400` if invalid |
| GET | `/api/bookings/{code}?token=` | View own booking |
| DELETE | `/api/bookings/{code}?token=` | Cancel (blocked within 24 h) |

Responses: `409` = valid time but just taken by someone else · `422` = time is never bookable (outside hours, inside the 2 h lead time, beyond 30 days).

Rules on the server: book at least 2 h ahead and at most 30 days ahead, only within working hours, the service must fit before closing, phone validated, and rate limiting on `POST`.
"Any barber" picks the barber with the fewest bookings that day, for a fair spread.

## 7. Availability algorithm (one service, one day)

1. Get the barber's working hours for that weekday and convert to UTC.
2. Remove time off and already-taken `BookingSlot`s.
3. Walk the free time in 15-min steps. A start time is offered if the **whole service length** fits without hitting a taken slot or closing time.
4. Drop times that are less than 2 h from now.
5. For "any barber", merge every barber's result and remember who has each time.

This lives in a pure `AvailabilityService` class with lots of unit tests: edge of closing time, lunch gap, DST days, fully booked day.

## 8. Frontend details

- The booking flow is a stepper with its state in the URL (`/book?service=fade&barber=sofia&date=2026-12-04`), so refresh and back button work and links can be shared.
- Loading uses skeleton slots. Empty state: "No free times this day, try Friday" with a link to the next free day.
- A `409` on confirm puts the customer back on the time step with a friendly message and fresh availability.
- Design tokens and components are lifted from the mockup: `PoleDivider` (spinning), pinstripe hero, ticket stub, menu board.
- Language: the `lang` attribute, `Intl.DateTimeFormat` for "Tor 4 dec" / "Thu 4 Dec", and kr prices formatted per language.

## 9. Testing

| Kind | Examples |
|---|---|
| Unit (C#) | AvailabilityService: fits before closing, skips taken slots, DST, 2 h lead time |
| Integration (C#) | Real SQL Server in Testcontainers: create booking → 201; **20 parallel requests for the same slot → exactly one 201**; cancel inside 24 h → 400 |
| Component (React) | TimeStep shows taken slots disabled; switching to SV translates labels; form validation messages |
| E2E (stretch) | Playwright: book a skin fade with Sofia, see the ticket, cancel it |

## 10. Milestones

| # | Milestone | Done when |
|---|---|---|
| 1 ✅ | Setup | Monorepo, Vite app, .NET API, SQL Server in Docker, CI running "hello world" tests |
| 2 ✅ | Data + read API | Migrations, seed data (3 barbers, 6 services, hours), `GET` services, barbers and availability, with unit tests |
| 3 ✅ | Booking API | `POST` / `GET` / `DELETE` bookings, slot table, concurrency integration test passing |
| 4 ✅ | Home page | Mockup design rebuilt in React components, fed by the API |
| 5 ✅ | Booking flow | All 5 steps, URL state, 409 handling, confirmation ticket, manage page |
| 6 ✅ | i18n + polish | EN/SV complete, a11y pass, reduced motion, mobile QA |
| 7 | Ship | Deployed to Netlify + Azure, README with screenshots and an architecture diagram |
| 8 | Portfolio | New card in `~/Desktop/Portfolio/projects.json` (public, live + repo links), with a custom `booking` preview: an animated week grid where slots fill in |

## 10b. Phase 2 — staff dashboard (after the MVP)

Moves "staff / admin dashboard" out of *Not now*. Customers still book as guests; only staff log in.

| # | Milestone | Done when |
|---|---|---|
| 9 ✅ | Staff auth API | `StaffUsers` table (owner + one account per barber, seeded demo logins), hashed passwords, `POST /api/staff/login` returns a JWT, role-based policies, login rate limit, integration tests incl. "a barber can't see another barber's bookings" |
| 10 ✅ | Staff API | Day schedule, mark completed / no-show, staff cancel (no 24 h cutoff), time off that blocks availability and refuses to overlap confirmed bookings |
| 11 | Dashboard UI | `/staff/login` and `/staff` in React: day view per barber, status actions, time-off form, protected routes, EN/SV, a11y-checked; the GitHub Pages demo supports it in the browser |
| 12 | E2E | Playwright tests of the customer booking flow and the staff flow, run in CI |

Time off is stored as slot rows too (`BookingSlot` belongs to either a booking or a time off), so the existing `(BarberId, SlotStartUtc)` key makes the database refuse any overlap between bookings and time off, the same way it refuses double bookings.

Auth choice: **JWT bearer** (not cookies), because the client and the API live on different domains (Pages/Netlify + Azure) and cross-site cookies are blocked by Safari. Short-lived token (8 h) kept in `sessionStorage`.

## 11. Decisions to confirm

1. **SQL Server** (matches CV, slightly more setup) or **PostgreSQL** (simpler free hosting)? Recommended: SQL Server.
2. Keep the **"Any barber"** option? Recommended: yes, it's good for the algorithm story.
3. **Confirmation email**: include in the MVP or leave as stretch? Recommended: stretch.
