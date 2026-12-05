# Dot & Dapper — Barbershop Booking

A full-stack booking system for a (fictional) retro barbershop in Malmö.
Customers pick a service, a barber and a free time, and the system guarantees no double bookings.

**▶ Live demo: https://sp1zy.github.io/dot-and-dapper/**: the full booking flow in your browser. The demo build answers API calls in the browser ([`client/src/api/demo`](client/src/api/demo)) with the same data and rules as the real API, so bookings are saved only on your device. Hosting the real API + SQL Server is the next milestone.

> **Status:** 🚧 Booking works end to end in English and Swedish (milestones 1–6). Now building **phase 2, a staff dashboard with login**: milestones 9 (staff auth API) and 10 (staff API: schedule, statuses, time off) are done; the dashboard UI is next. See the [build plan](docs/PLAN.md).

![Home page](docs/design/app-1.png)

| Menu | Barbers (live next-free times) | Mobile (Swedish) |
|---|---|---|
| ![Menu](docs/design/app-2.png) | ![Barbers](docs/design/app-3.png) | ![Mobile](docs/design/app-mobile-1.png) |

### Booking flow

Service → barber (or **any barber**) → day & time → details → confirmed ticket with a private link to view or cancel.

| Pick a barber | Pick a day and time | Your details |
|---|---|---|
| ![Barber step](docs/design/app-book-2-barber.png) | ![Time step](docs/design/app-book-3-time.png) | ![Details step](docs/design/app-book-4-details.png) |

| Confirmed ticket | Someone else got there first | Mobile (Swedish) | Cancelled (Swedish) |
|---|---|---|---|
| ![Confirmed](docs/design/app-book-5-confirmed.png) | ![Just taken](docs/design/app-book-taken.png) | ![Mobile time step](docs/design/app-mobile-book-time-sv.png) | ![Cancelled](docs/design/app-mobile-cancelled-sv.png) |

## Stack

| | |
|---|---|
| Frontend | React · TypeScript · Vite · React Router · TanStack Query · react-i18next · CSS Modules · Vitest + Testing Library |
| Backend | ASP.NET Core (.NET 10) minimal APIs · xUnit + WebApplicationFactory + Testcontainers |
| Database | SQL Server + Entity Framework Core (migrations + seed data) |
| CI | GitHub Actions — lint, test and build both apps on every push |

## Project layout

```
client/            React app (Vite)
api/               ASP.NET Core API + tests (DotDapper.slnx)
docs/PLAN.md       Scope, data model, API design, milestones
docs/design/       Static HTML mockup + screenshots
docker-compose.yml Local SQL Server
```

## Run it locally

Requirements: Node 20+, .NET 10 SDK, Docker.

```bash
# 1. Database (SQL Server in Docker)
docker compose up -d

# 2. API  → http://localhost:5080  (OpenAPI: /openapi/v1.json)
#    Applies migrations + seed data automatically in Development.
cd api
dotnet run --project src/DotDapper.Api

# 3. Client → http://localhost:5173  (proxies /api to the API)
cd client
npm install
npm run dev            # add `-- --host` to open it from a phone on the same Wi-Fi
```

## API

| Method | Route | What it returns |
|---|---|---|
| GET | `/api/shop` | Name, time zone, opening hours |
| GET | `/api/services?lang=sv` | Menu (EN/SV via `?lang=` or `Accept-Language`) |
| GET | `/api/barbers?serviceId=skin-fade` | Barbers who offer the service + their next free time |
| GET | `/api/availability?serviceId=skin-fade&barberId=sofia&date=2026-12-03` | Free start times for one day (`barberId` omitted or `any` = any barber) |
| GET | `/api/availability/days?serviceId=skin-fade&from=…&to=…` | Free-time count per day, to grey out full/closed days |
| POST | `/api/bookings` | Book a time → `201` with ticket + private manage link · `409` just taken · `422` not bookable · `400` invalid |
| GET | `/api/bookings/{code}?token=…` | View your booking (wrong token = `404`, so codes can't be probed) |
| DELETE | `/api/bookings/{code}?token=…` | Cancel → frees the time again. Refused (`409`) within 24 h of the appointment |
| POST | `/api/staff/login` | Staff login → `200` with a JWT (8 h) · `401` wrong email or password · `429` too many attempts |
| GET | `/api/staff/me` | The logged-in staff member (needs `Authorization: Bearer <token>`) |
| GET | `/api/staff/schedule?date=2026-12-08&barberId=sofia` | Staff: one day per barber (working hours, time off, every booking with customer details). Owner sees all barbers, a barber only themselves (`403` for anyone else) |
| PATCH | `/api/staff/bookings/{code}` | Staff: `{ "status": "completed" \| "no-show" \| "confirmed" }` once the appointment has started (`409` before; `confirmed` undoes a mistake) |
| DELETE | `/api/staff/bookings/{code}` | Staff cancel: no 24 h cutoff, frees the time. Another barber's booking = `404` |
| GET | `/api/staff/time-off` | Staff: upcoming time off |
| POST | `/api/staff/time-off` | Staff: block time `{ barberId, start, end, reason }` → `201` · `409` overlaps a booking (names it) or other time off · `403` someone else's chair |
| DELETE | `/api/staff/time-off/{id}` | Staff: remove time off → `204`, the time is bookable again |

Example:

```http
POST /api/bookings
{ "serviceId": "skin-fade", "barberId": "any", "start": "2026-12-17T13:00:00+01:00",
  "customerName": "Christian", "phone": "070-123 45 67", "email": null, "language": "sv" }
```

### How availability works

Time is split into **15-minute slots**. A 50-minute skin fade needs 4 slots. A start time is offered only when every slot is inside the barber's working hours, not taken, not in their time off, and at least 2 hours from now (max 30 days ahead).
Bookings store one `BookingSlot` row per slot with the primary key **(BarberId, SlotStartUtc)**, so the **database itself rejects double bookings**, even if two customers click at the same moment.
All times are stored in UTC and converted to `Europe/Stockholm`, so summer/winter time changes are handled (and tested).

**Race test:** 20 simultaneous requests for the same slot → exactly one `201`, nineteen `409`. Run against a real SQL Server, most of the rejections come from the database constraint itself, not the up-front availability check — the race is real and the database wins it.
**Any barber** goes to whoever has the fewest bookings that day; if they lose a race, the next free barber is tried before answering `409`.

Guest bookings get a short code (`DD-7K3QX`) and a 256-bit manage token. Only the token's SHA-256 hash is stored. Phone numbers are normalised to E.164 (`070-123 45 67` → `+46701234567`). Creating bookings is rate-limited per IP.

The logic lives in a pure `AvailabilityCalculator` (no database, no clock) with its own unit tests; `AvailabilityService` loads the data and feeds it in.

### Staff login (phase 2)

Customers never log in. Staff do: the owner sees the whole shop, each barber sees only their own chair.

- Passwords are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2, salted per user), never stored as text.
- Login returns a signed **JWT** with the role (`owner` / `barber`) and the barber it belongs to. JWT rather than cookies because the client and API run on different domains, where Safari blocks cross-site cookies.
- Endpoints are protected with role-based authorization policies (`staff`, `owner`).
- A wrong password and an unknown email give the same `401` and take the same time (a dummy hash is checked), so staff emails can't be discovered. Login attempts are rate-limited per IP.
- Token lifetimes are checked against the app's `TimeProvider`, so tests can prove an expired token is rejected.

**Demo logins** (seeded at startup when `Staff:SeedDemoAccounts` is true): `owner@dotdapper.demo`, `vinnie@dotdapper.demo`, `sofia@dotdapper.demo`, `ali@dotdapper.demo`, all with the password `dapper-demo`. A real shop would turn the flag off.
The signing key comes from config (`Jwt:SigningKey`, 32+ characters). The development key is in `appsettings.Development.json`; production sets its own secret.

### Staff API (phase 2)

Everything under `/api/staff` needs a staff token. What you get is narrowed by who you are: the owner sees the whole shop, a barber only their own chair. A barber asking for someone else's schedule gets `403`; someone else's booking or time off is simply `404`, so barbers can't probe each other's data.

- **Day schedule** per barber: working hours, time off and every booking (including cancelled ones, greyed out by the UI) with the customer's full phone number, so the shop can call.
- **After the appointment:** mark it `completed` or `no-show` (only once it has started), or set it back to `confirmed` to fix a mis-tap. A no-show keeps its time blocked; cancelled bookings are final because their time may already be resold. The rules live in a pure `BookingStatusRules` class with unit tests for every transition.
- **Staff cancel** works any time (customers are cut off 24 h before) and frees the time immediately.
- **Time off that the database enforces.** Time off claims the same `BookingSlot` rows as bookings (a slot row now belongs to *either* a booking *or* time off, guarded by a check constraint). So the same primary key that stops double bookings also stops a booking and time off from overlapping, in both directions and under races. The API checks first so it can answer `409` with the booking codes in the way (`"Sofia has a booking in that time (DD-DA3E7). Cancel or move it first."`); if a customer books in the split second between that check and the insert, the insert itself fails and the same `409` comes back.
- **Race test:** 10 customers and the owner try to take the same 10:00 slot at the same moment (bookings vs. a 09:00–12:00 time off) → exactly one of them wins and the slot exists once in the database, every time.

### How the booking flow works (client)

- **The URL is the state.** Every choice is a query parameter (`/book?service=skin-fade&barber=any&date=2026-12-10&time=10:30`), so refresh, the back button and shared links all land on the right step. Changing an earlier choice clears the later ones, and a link to a service, barber or time that no longer exists falls back to the step where you can pick again.
- **Only real free times.** The day strip comes from `/api/availability/days` (closed and full days are disabled, the first free day is picked for you); the time grid from `/api/availability`.
- **Losing the race is handled.** If the API answers `409` (someone booked that time a moment ago), you go back to the time step with a "Just taken!" message and freshly loaded times. `400` field errors from the API are shown next to the right input.
- **Confirmation = manage page.** After booking you land on `/booking/{code}?token=…`, the same private page you can bookmark to view or cancel later (cancel asks for confirmation; inside 24 h it explains to call the shop instead).
- **Accessible.** Each step moves keyboard focus to its heading, choices are buttons with `aria-pressed`, the step list marks the current step with `aria-current`, and form errors are linked with `aria-describedby`.

## Accessibility

- **Automated:** every page and every booking step is scanned with [axe-core](https://github.com/dequelabs/axe-core) in the test suite (`src/pages/Accessibility.test.tsx`), so a regression fails CI.
- **In a real browser:** axe with the WCAG 2.0/2.1/2.2 A + AA and best-practice rules (including colour contrast and tap-target size) → **0 issues** on 7 pages × 2 languages × 3 screen widths (1440, 390 and 320 px).
- **Keyboard:** "Skip to content" link, visible focus everywhere, and focus moves to the heading of each new booking step.
- **Screen readers:** one `h1` per page, translated tab titles (`Who do you want? · Book a chair · Dot & Dapper`), `lang` switches with the language, choices are buttons with `aria-pressed`, the step list uses `aria-current="step"`, form errors are linked with `aria-describedby`, and alerts use `role="alert"`.
- **Motion:** `prefers-reduced-motion` turns off every animation, and a **Pause animations** button in the footer stops the spinning barber poles for anyone (WCAG 2.2.2); the choice is remembered.
- **Small phones:** checked down to 320 px wide; nothing is cut off.

| Form errors on a phone |
|---|
| ![Form errors](docs/design/app-mobile-details-errors.png) |

## Live demo build

The public demo is deployed to GitHub Pages by [`.github/workflows/pages.yml`](.github/workflows/pages.yml) on every push to `main`:

- `VITE_DEMO=true` swaps the network layer for an in-browser version of the API (`client/src/api/demo/demoApi.ts`): same services, barbers and working hours as the seed data, the same availability rules (15-min slots, whole service must fit, 2 h lead time, 30 days ahead, 24 h cancellation), and no double bookings. Some times are pre-filled as booked so the calendar looks like a real shop.
- `BASE_PATH=/dot-and-dapper/` sets Vite's `base` and React Router's `basename`; `404.html` is a copy of `index.html` so private links like `/booking/DD-K7Q2M?token=…` work on a static host.
- A banner on every page says it's a demo. The demo code is loaded only in that build.

```bash
cd client
VITE_DEMO=true npm run dev   # try the demo locally, no API or database needed
```

## Tests

```bash
cd client && npm test
cd api && dotnet test   # needs Docker running: integration tests start their own SQL Server via Testcontainers
```

New migration: `dotnet tool restore && dotnet ef migrations add <Name> --project api/src/DotDapper.Api --output-dir Data/Migrations`

## Design

The look is a 1950s barbershop: pinstripe wallpaper, spinning barber-pole dividers, slab type and ticket-stub booking.
Open [`docs/design/mockup.html`](docs/design/mockup.html) in a browser to see the static mockup (EN/SV switch included).
