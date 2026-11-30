# Dot & Dapper — Barbershop Booking

A full-stack booking system for a (fictional) retro barbershop in Malmö.
Customers pick a service, a barber and a free time, and the system guarantees no double bookings.

> **Status:** 🚧 Milestone 2 of 8 — database + availability API done. See the [build plan](docs/PLAN.md).

![Design mockup](docs/design/preview-1.png)

## Stack

| | |
|---|---|
| Frontend | React · TypeScript · Vite · Vitest + Testing Library |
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
npm run dev
```

## API

| Method | Route | What it returns |
|---|---|---|
| GET | `/api/shop` | Name, time zone, opening hours |
| GET | `/api/services?lang=sv` | Menu (EN/SV via `?lang=` or `Accept-Language`) |
| GET | `/api/barbers?serviceId=skin-fade` | Barbers who offer the service + their next free time |
| GET | `/api/availability?serviceId=skin-fade&barberId=sofia&date=2026-12-03` | Free start times for one day (`barberId` omitted or `any` = any barber) |
| GET | `/api/availability/days?serviceId=skin-fade&from=…&to=…` | Free-time count per day, to grey out full/closed days |

### How availability works

Time is split into **15-minute slots**. A 50-minute skin fade needs 4 slots. A start time is offered only when every slot is inside the barber's working hours, not taken, not in their time off, and at least 2 hours from now (max 30 days ahead).
Bookings store one `BookingSlot` row per slot with the primary key **(BarberId, SlotStartUtc)**, so the **database itself rejects double bookings**, even if two customers click at the same moment.
All times are stored in UTC and converted to `Europe/Stockholm`, so summer/winter time changes are handled (and tested).

The logic lives in a pure `AvailabilityCalculator` (no database, no clock) with its own unit tests; `AvailabilityService` loads the data and feeds it in.

## Tests

```bash
cd client && npm test
cd api && dotnet test   # needs Docker running: integration tests start their own SQL Server via Testcontainers
```

New migration: `dotnet tool restore && dotnet ef migrations add <Name> --project api/src/DotDapper.Api --output-dir Data/Migrations`

## Design

The look is a 1950s barbershop: pinstripe wallpaper, spinning barber-pole dividers, slab type and ticket-stub booking.
Open [`docs/design/mockup.html`](docs/design/mockup.html) in a browser to see the static mockup (EN/SV switch included).
