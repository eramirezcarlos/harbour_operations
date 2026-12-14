# Harbour Ops

A full-stack maintenance tracker for small fleets: tugs, barges, ferries and offshore supply vessels.
Crews log scheduled maintenance per vessel, see what is overdue or due this week, and complete jobs.
Completing a recurring job automatically schedules the next one.

**Stack:** C# / .NET 8 · ASP.NET Core Web API · Entity Framework Core · PostgreSQL · Vue 3 · TypeScript · Pinia · Vue Router · Less · xUnit · Vitest · Docker · Caddy · GitHub Actions

## Features

- Fleet dashboard: open, due-soon (7 days) and overdue counts, plus a "needs attention" list
- Vessels with IMO number validation (check digit) and uniqueness
- Maintenance tasks with priority, due date and optional repeat interval
- Completing a recurring task schedules the next occurrence from the completion date, so a late job does not leave the next one already overdue
- Filter tasks by vessel and status; filters are kept in the URL
- Errors returned as RFC 7807 problem details and shown in the UI
- Swagger UI at `/swagger`, health check at `/health`

## Project layout

```
backend/
  src/HarbourOps.Api/      ASP.NET Core 8 Web API
    Domain/                Entities and enums
    Services/              Business rules (MaintenanceRules) and application service
    Data/                  EF Core DbContext, migrations, seed data
    Controllers/           REST endpoints
  tests/HarbourOps.Tests/  xUnit tests (rules + service with EF Core InMemory)
frontend/                  Vue 3 + TypeScript + Pinia + Less (Vite)
docker-compose.yml         PostgreSQL + API + Caddy (serves the SPA, proxies /api, automatic HTTPS)
.github/workflows/ci.yml   Build and test both apps; optional deploy to Hetzner over SSH
deploy/HETZNER.md          Server setup guide
```

## Run locally

Requirements: .NET 8 SDK, Node 22, Docker.

```bash
# 1. Database
docker run -d --name harbour-db -p 5432:5432 \
  -e POSTGRES_DB=harbourops -e POSTGRES_USER=harbour -e POSTGRES_PASSWORD=harbour postgres:16-alpine

# 2. API (applies migrations and seeds demo data on start) -> http://localhost:5080/swagger
cd backend
dotnet run --project src/HarbourOps.Api --launch-profile http

# 3. Front end -> http://localhost:5173
cd frontend
npm install
npm run dev
```

Or run everything in containers:

```bash
cp .env.example .env   # set POSTGRES_PASSWORD
docker compose up -d --build
# open http://localhost
```

## Tests

```bash
cd backend && dotnet test     # xUnit: business rules + service tests
cd frontend && npm test       # Vitest: client-side validation
```

## API

| Method | Path | Description |
| --- | --- | --- |
| GET | /api/dashboard | Counts and tasks needing attention |
| GET | /api/vessels | Vessels with open and overdue counts |
| POST | /api/vessels | Create a vessel |
| GET | /api/tasks?vesselId=&status= | List tasks (status: Upcoming, DueSoon, Overdue, Completed) |
| POST | /api/tasks | Create a task |
| POST | /api/tasks/{id}/complete | Complete a task; returns the next occurrence if recurring |

## Database migrations

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <Name> -p src/HarbourOps.Api -o Data/Migrations
```

## Roadmap

- Authentication (ASP.NET Core Identity + JWT) and per-company data
- Inspection checklists and attachments (photos, certificates)
- Audit log of changes for compliance
- Integration tests with Testcontainers for PostgreSQL
