# Event Booking API

A modular monolith API built with .NET 10 for event management, seat reservations, bookings, and payments. Designed as a learning project to practice EF Core, Redis caching, RabbitMQ messaging, and production-grade backend patterns.

## Architecture

```
src/
├── EventApp.Api/                    # ASP.NET Core API host
├── EventApp.Workers/                # Background worker host
├── BuildingBlocks/
│   ├── EventApp.SharedKernel/       # Entity, AggregateRoot, domain abstractions
│   ├── EventApp.Contracts/          # Configuration options, cross-module contracts
│   └── EventApp.Infrastructure/     # Serilog, correlation IDs, shared infrastructure
├── Modules/
│   ├── Identity/                    # Users, authentication, JWT, roles
│   ├── Events/                      # Events, event schedules, publishing
│   ├── Venues/                      # Venues, sections, seats
│   ├── Bookings/                    # Seat reservations, booking lifecycle
│   ├── Payments/                    # Payment records, processing workflow
│   └── Notifications/               # Notification processing
tests/
├── ArchitectureTests/               # Module boundary enforcement
└── IntegrationTests/                # EF Core + database integration
```

Each module follows a strict layered architecture:

```
<Module>.Api        → Endpoints, module registration
<Module>.Application → Commands, Queries, Handlers, Validators (CQRS)
<Module>.Domain     → Entities, Enums, business rules
<Module>.Infrastructure → DbContext, repositories, external services
```

Modules communicate via scalar IDs and public contracts, never through direct `DbContext` access or EF navigation properties.

## Tech Stack

| Component | Technology |
|-----------|-----------|
| Runtime | .NET 10 |
| ORM | EF Core 10 with SQL Server |
| Auth | JWT Bearer + BCrypt password hashing |
| CQRS | MediatR |
| Validation | FluentValidation |
| API Docs | Scalar (OpenAPI) |
| Logging | Serilog with correlation IDs |
| Cache | Redis (planned Phase 6) |
| Messaging | RabbitMQ (planned Phase 8) |
| Containers | Docker Compose |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [SQL Server Management Studio](https://learn.microsoft.com/en-us/sql/ssms/download-sql-server-management-studio-ssms) (optional, for DB inspection)

## Quick Start

### 1. Start dependencies

```powershell
docker compose up -d sql-server redis rabbitmq
```

### 2. Set local connection string

The development config in `src/EventApp.Api/appsettings.Development.json` uses Docker hostnames (`sql-server`). For local `dotnet run`, update it to:

```json
{
  "Database": {
    "ConnectionString": "Server=localhost,1433;Database=EventApp;User Id=sa;Password=Your_password123!;TrustServerCertificate=True"
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "RabbitMq": {
    "HostName": "localhost"
  }
}
```

### 3. Apply migrations

```powershell
$env:Database__ConnectionString = "Server=localhost,1433;Database=EventApp;User Id=sa;Password=Your_password123!;TrustServerCertificate=True"

dotnet ef database update --project src/Modules/Identity/Identity.Infrastructure --startup-project src/EventApp.Api --context IdentityDbContext
dotnet ef database update --project src/Modules/Events/Events.Infrastructure --startup-project src/EventApp.Api --context EventsDbContext
dotnet ef database update --project src/Modules/Venues/Venues.Infrastructure --startup-project src/EventApp.Api --context VenuesDbContext
dotnet ef database update --project src/Modules/Bookings/Bookings.Infrastructure --startup-project src/EventApp.Api --context BookingsDbContext
dotnet ef database update --project src/Modules/Payments/Payments.Infrastructure --startup-project src/EventApp.Api --context PaymentsDbContext
dotnet ef database update --project src/Modules/Notifications/Notifications.Infrastructure --startup-project src/EventApp.Api --context NotificationsDbContext
```

### 4. Run the API

```powershell
dotnet run --project src/EventApp.Api
```

The API starts at `http://localhost:5193`.

### 5. Verify

```powershell
Invoke-RestMethod http://localhost:5193/healthz
```

## Docker Compose

To run the API inside Docker (uses container hostnames automatically):

```powershell
docker compose up --build
```

The API is available at `http://localhost:8080`.

Services exposed:

| Service | Port | Purpose |
|---------|------|---------|
| API | 8080 | ASP.NET Core API |
| SQL Server | 1433 | Relational database |
| Redis | 6379 | Caching / temporary holds |
| RabbitMQ | 5672 | Message broker |
| RabbitMQ Management | 15672 | Web UI for queues |

## API Documentation

In Development mode, Scalar provides interactive API documentation:

- **Scalar UI**: `http://localhost:5193/scalar/v1`
- **OpenAPI JSON**: `http://localhost:5193/openapi/v1.json`

## Development Seed Data

On startup in Development mode, the API seeds:

| Entity | Email | Password | Role |
|--------|-------|----------|------|
| Admin User | admin@eventapp.dev | Password123! | Admin |
| Regular User | user@eventapp.dev | Password123! | User |

Plus a venue with 3 seats, 2 events (draft + published), and event seat inventory.

Seed is idempotent — restarting the API does not duplicate records.

## API Endpoints (Phase 3)

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | /api/identity/register | Public | Create a new user account |
| POST | /api/identity/login | Public | Authenticate and get JWT |
| GET | /api/identity/profile | JWT | Get current user profile |
| PUT | /api/identity/profile | JWT | Update current user profile |
| GET | /healthz | Public | Health check |

## Conventions

### CQRS

All modules use MediatR for CQRS:
- **Commands** modify state, call `SaveChangesAsync` exactly once
- **Queries** read state, never call `SaveChangesAsync`
- **Validators** run before handlers via FluentValidation pipeline behavior

### Logging

- Structured logging with `ILogger<T>` and named parameters
- Correlation IDs propagated across requests
- Log meaningful state transitions only, never secrets

### Module Boundaries

- Each module owns its own `DbContext`, migrations, and SQL schema
- Cross-module references use scalar IDs, not EF navigation properties
- Architecture tests enforce boundaries at build time

## Project Status

See `docs/Roadmap.md` for the full implementation roadmap.

- [x] Phase 1 — Project Foundation
- [x] Phase 2 — Database & EF Core Foundation
- [x] Phase 3 — Identity & Users
- [x] Phase 4 — Venue & Event Management
- [x] Phase 5 — Booking Core
- [x] Phase 6 — Redis Caching
- [x] Phase 7 — Temporary Seat Holds
- [ ] Phase 8 — RabbitMQ & Messaging
- [ ] Phase 9 — Reliable Messaging
- [ ] Phase 10 — Payments
- [ ] Phase 11 — Notifications
- [ ] Phase 12 — Validation & API Quality
- [ ] Phase 13 — Testing
- [ ] Phase 14 — Observability
- [ ] Phase 15 — Performance & Production Hardening
- [ ] Phase 16 — Final Production Setup

## Documentation

- `docs/Architecture.md` — Modular monolith structure and rules
- `docs/DB&ERD.md` — Entity-relationship diagram and indexes
- `docs/Requirements&BusinessRules.md` — Functional requirements and business rules
- `docs/API.md` — Endpoint documentation
- `docs/Roadmap.md` — Implementation roadmap
