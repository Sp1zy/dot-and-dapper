# Dot & Dapper — Barbershop Booking

A full-stack booking system for a (fictional) retro barbershop in Malmö.
Customers pick a service, a barber and a free time, and the system guarantees no double bookings.

> **Status:** 🚧 Milestone 1 of 8 — project setup. See the [build plan](docs/PLAN.md).

![Design mockup](docs/design/preview-1.png)

## Stack

| | |
|---|---|
| Frontend | React · TypeScript · Vite · Vitest + Testing Library |
| Backend | ASP.NET Core (.NET 10) minimal APIs · xUnit + WebApplicationFactory |
| Database | SQL Server + Entity Framework Core *(milestone 2)* |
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

Requirements: Node 20+, .NET 10 SDK, Docker (for the database from milestone 2).

```bash
# 1. Database (from milestone 2)
docker compose up -d

# 2. API  → http://localhost:5080  (OpenAPI: /openapi/v1.json)
cd api
dotnet run --project src/DotDapper.Api

# 3. Client → http://localhost:5173  (proxies /api to the API)
cd client
npm install
npm run dev
```

## Tests

```bash
cd client && npm test
cd api && dotnet test
```

## Design

The look is a 1950s barbershop: pinstripe wallpaper, spinning barber-pole dividers, slab type and ticket-stub booking.
Open [`docs/design/mockup.html`](docs/design/mockup.html) in a browser to see the static mockup (EN/SV switch included).
