# EventBookingAPI Agent Guide

## Current State

- `EventApp.slnx` contains a .NET 10 modular monolith with isolated Identity, Events, Venues, Bookings, Payments, and Notifications modules.
- The API host (`EventApp.Api`) and worker host (`EventApp.Workers`) start successfully with module registration seams in place.
- Module domains are empty shells; no entities, DbContexts, migrations, or business logic exist yet.
- Docker Compose provides local SQL Server, Redis, and RabbitMQ. The API is horizontally ready and stateless.
- Treat `docs/` as the implementation blueprint, not as a description of existing code. Every roadmap phase remains unchecked in `docs/Roadmap.md` (except Phase 1).
- Use SQL Server for the relational database. Do not introduce PostgreSQL despite older docs listing it as an alternative.

## Source-of-Truth Docs

- Read `docs/Architecture.md` before changing application structure; the intended destination is an ASP.NET Core modular monolith with isolated Identity, Events, Venues, Bookings, Payments, and Notifications modules.
- Read `docs/DB&ERD.md` before changing persistence; it defines the ERD, constraints, indexes, and SQL Server-relevant optimistic-concurrency requirements.
- Read `docs/Requirements&BusinessRules.md` before changing booking, payment, caching, or messaging behavior.

## Architectural Boundaries

- Keep each module's Domain free of EF Core, ASP.NET Core, Redis, RabbitMQ, and other modules' infrastructure.
- A module must not query another module's tables/`DbContext` or map cross-module EF navigation properties; use scalar external IDs plus explicit public contracts or integration events.
- Give each module its own `DbContext`, migrations, and SQL Server schema. Keep integration-event contracts and small shared abstractions outside business modules.

## Endpoint Documentation Rule

Every API endpoint must be documented in `docs/API.md` with the following fields:

- **Title**: Short name for the endpoint (e.g. "Create Booking")
- **Description**: What the endpoint does, including business rules and constraints
- **Results**: All possible HTTP status codes and their response shapes (success and error)

Format each endpoint as:

```
### Title

**Method**: POST
**Path**: /api/bookings

**Description**: Creates a new booking for the authenticated user. Reserves
requested seats atomically. Returns 409 if any seat is already reserved.

**Results**:
- 201 Created: Booking created successfully
- 400 Bad Request: Validation failed
- 409 Conflict: Seat already reserved
- 500 Internal Server Error: Unexpected failure
```

Document endpoints before merging. Do not add endpoints without a corresponding entry.

## Booking Reliability

- Seat reservation correctness is database-authoritative: reserve all requested seats atomically and prevent concurrent reservations for the same event seat from both succeeding. Use the documented `RowVersion` concurrency tokens and `(EventId, SeatId)` uniqueness.
- Redis is only a cache or temporary-hold aid; stale or unavailable Redis must not determine final reservation state.
- Persist an outbox message in the same transaction as booking changes. RabbitMQ consumers must be idempotent because duplicate delivery is expected; track processed messages and use unique payment idempotency keys.

## Scaling Constraints

- The API is stateless and can be horizontally scaled by running multiple replicas behind a reverse proxy/load balancer.
- Workers must not be horizontally scaled until idempotent processing and outbox/inbox patterns are implemented.
- Configuration is environment-variable driven; no local state is stored on the API or worker containers.

## Observability and Logging

- `EventApp.Infrastructure` owns the shared Serilog configuration in `Observability/Logging/`. Do not create module-level Serilog pipelines.
- Use dependency-injected `ILogger<T>` in handlers, endpoints, infrastructure services, and workers. Do not use `Log.` static methods outside the host composition root.
- Use structured message templates, never string interpolation: `logger.LogInformation("Booking {BookingId} created for {UserId}", bookingId, userId)`.
- Log meaningful state transitions: booking created, expired, payment succeeded, payment failed, message received, retry attempted, dead-lettered.
- Do not log trivial method entry/exit, passwords, tokens, connection strings, or payment secrets.
- Preserve `CorrelationId` across API, Outbox, and RabbitMQ consumer flows. Propagate it through integration events wherever possible.
- Unhandled exceptions are logged once at the application boundary through global exception handling. Do not log-and-rethrow the same exception at every layer.
- EF Core SQL logging stays at `Warning` in production. Development may enable `Information` for diagnostics. Never enable sensitive-data logging.

## Domain Organization

- Keep domain entities in the module's `Domain/Entities/` directory.
- Keep domain enums in the module's `Domain/Enums/` directory.
- Do not colocate enum declarations with entity classes unless the enum is a private implementation detail.
- Example structure:
  ```
  <Module>.Domain/
    Entities/
      Booking.cs
      BookingItem.cs
    Enums/
      BookingStatus.cs
      EventSeatStatus.cs
  ```

## EF Core Design-Time Factories

- Each module's Infrastructure project has a design-time `IDesignTimeDbContextFactory<TContext>` for `dotnet ef` migrations.
- Factories must read the connection string from `appsettings.json` / `appsettings.Development.json` / environment variables.
- Never hardcode connection strings in design-time factories.
- Use `DatabaseOptions.SectionName` ("Database") to resolve the connection string, consistent with runtime configuration.
- Throw `InvalidOperationException` with a clear message when no connection string is configured.

## Development Seed Data

- Development seed data lives in `EventApp.Api/Seeding/`.
- Do not seed placeholder passwords or dummy hashes; defer Identity user seeding until the password hasher is implemented (Phase 3).
- Ensure seed data is self-contained within module boundaries; do not reference entities from other modules unless the dependency is already established.
- Seed methods must be idempotent (check for existing records before inserting).
