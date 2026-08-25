# Event Booking API

A .NET 10 modular monolith for event discovery, seat reservation, simulated payments, and asynchronous notifications. The project demonstrates practical backend reliability patterns: SQL Server optimistic concurrency, Redis coordination with a database fallback, idempotent payment and message handling, transactional outbox delivery, and RabbitMQ retry workflows.

## Engineering Highlights

| Area | Implementation |
|---|---|
| Modular architecture | Six business modules with separate Domain, Application, Infrastructure, and API projects; each module owns its `DbContext`, SQL schema, migrations, and persistence model. |
| Seat-reservation correctness | Per-event inventory uses a unique `(EventId, SeatId)` index and SQL Server `rowversion` tokens. Redis temporary holds reduce contention, while SQL Server remains the final authority. |
| Atomic booking writes | A pending booking, its items, and event-seat state changes are persisted together through EF Core's transaction-backed `SaveChangesAsync`. |
| Payment idempotency | Client-supplied idempotency keys return the original payment result on replay. Booking payment claiming prevents competing payment attempts from processing the same booking. |
| Reliable messaging | Payments and booking confirmation persist outbox records with business state; a lease-based worker publishes them to RabbitMQ. |
| Idempotent consumers | Inbox records are uniquely constrained by `(ConsumerName, MessageId)`, making redelivered RabbitMQ messages safe to process. |
| Failure handling | Durable queues, manual acknowledgements, bounded consumer retries, delayed retry queues, dead-letter queues, and outbox retry/lease recovery. |
| Observability | Structured Serilog logging, HTTP `X-Correlation-ID` middleware, and message/correlation metadata propagated through worker flows. |
| API quality | MediatR CQRS, FluentValidation pipeline behavior, JWT authorization, RFC 9457-style problem responses, OpenAPI, and Scalar. |

## Architecture

```mermaid
flowchart TB
    Client[Client] --> API[ASP.NET Core API]
    API --> Identity[Identity]
    API --> Events[Events]
    API --> Venues[Venues]
    API --> Bookings[Bookings]
    API --> Payments[Payments]
    API --> Notifications[Notifications]

    Identity --> SQL[(SQL Server)]
    Events --> SQL
    Venues --> SQL
    Bookings --> SQL
    Payments --> SQL
    Notifications --> SQL

    Events -. cache .-> Redis[(Redis)]
    Bookings -. temporary holds .-> Redis

    Bookings --> Outbox[Module Outbox]
    Payments --> Outbox
    Outbox --> Workers[Background Workers]
    Workers --> Rabbit[(RabbitMQ)]
    Rabbit --> Workers
```

The API and worker hosts run as separate processes, but modules remain in one solution and communicate through explicit contracts or integration events. Cross-module data is represented by scalar IDs, not EF Core navigation properties or direct cross-module `DbContext` access.

```text
<Module>.Api             endpoints and registration
<Module>.Application     CQRS commands, queries, validators, abstractions
<Module>.Domain          entities, enums, and business invariants
<Module>.Infrastructure  EF Core, repositories, external-service adapters
```

## Booking and Payment Flow

```mermaid
sequenceDiagram
    participant C as Client
    participant B as Bookings
    participant R as Redis
    participant S as SQL Server
    participant P as Payments
    participant O as Outbox Worker
    participant Q as RabbitMQ
    participant N as Notifications

    C->>B: Create booking for event seats
    B->>R: Atomically acquire temporary holds
    B->>S: Persist Pending booking, items, and Reserved EventSeats
    S-->>B: RowVersion verifies no concurrent update won
    B-->>C: Booking and reservation expiry

    C->>P: Pay with Idempotency-Key
    P->>B: Atomically claim booking for payment processing
    P->>S: Persist payment and payment-result outbox message
    O->>S: Claim pending outbox message with lease
    O->>Q: Publish persistent payment result
    Q->>B: Deliver result (manual acknowledgement)
    B->>S: Confirm booking, mark seats Booked, save inbox + notification outbox
    O->>Q: Publish notification event
    Q->>N: Deliver notification event
    N->>S: Persist notification once per message
```

### Concurrency Model

Two users can request the same seat at nearly the same time. Redis provides a fast all-or-nothing temporary hold for all seats in a request. The Lua script releases any partial acquisition if even one seat is held.

Redis is not trusted to decide the final outcome. `EventSeat` rows are uniquely identified by `(EventId, SeatId)` and include a SQL Server `rowversion` concurrency token. If two requests load the same available seat, only one update can save with the version it originally read; the other save is rejected by EF Core concurrency control. The database transaction also ensures that multi-seat booking state is committed entirely or not at all.

## Reliability Semantics

| Scenario | Behavior |
|---|---|
| Redis is unavailable | Cache operations degrade to misses and seat holds defer to SQL Server. Requests may face more database contention, but Redis unavailability does not decide reservation correctness. |
| RabbitMQ is unavailable | Already committed business changes remain durable with their outbox records. The publisher worker leaves failed messages pending and retries them after recovery. |
| Worker stops after claiming outbox work | The message lease expires and another worker iteration can reclaim it. |
| RabbitMQ redelivers a message | Consumers check their inbox by consumer name and message ID before applying side effects. |
| Consumer processing fails | The message is not acknowledged, then is sent through delayed retry queues. After the configured retry limit it is routed to a dead-letter queue for investigation. |
| Client repeats a payment request | The original payment is returned for the same idempotency key; the provider is not invoked again. |

The system intentionally provides at-least-once message delivery rather than claiming exactly-once delivery. Idempotent consumers and payment idempotency make duplicate delivery safe.

## Tech Stack

| Component | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core |
| Database | SQL Server with EF Core 10 |
| Authentication | JWT Bearer with BCrypt password hashing |
| Application pattern | MediatR CQRS and FluentValidation |
| Cache and coordination | Redis 7 |
| Asynchronous messaging | RabbitMQ 3 with durable queues, retries, and DLQs |
| Logging | Serilog and correlation IDs |
| API documentation | OpenAPI and Scalar |
| Local environment | Docker Compose and Testcontainers-based integration tests |

## Quick Start

### 1. Start dependencies

```powershell
docker compose up -d sql-server redis rabbitmq
```

### 2. Set local connection settings

The development configuration uses Docker hostnames. For local `dotnet run`, configure local endpoints through environment variables:

```powershell
$env:Database__ConnectionString = "Server=localhost,1433;Database=EventApp;User Id=sa;Password=Your_password123!;TrustServerCertificate=True"
$env:Redis__ConnectionString = "localhost:6379"
$env:RabbitMq__HostName = "localhost"
```

### 3. Apply module migrations

```powershell
dotnet ef database update --project src/Modules/Identity/Identity.Infrastructure --startup-project src/EventApp.Api --context IdentityDbContext
dotnet ef database update --project src/Modules/Events/Events.Infrastructure --startup-project src/EventApp.Api --context EventsDbContext
dotnet ef database update --project src/Modules/Venues/Venues.Infrastructure --startup-project src/EventApp.Api --context VenuesDbContext
dotnet ef database update --project src/Modules/Bookings/Bookings.Infrastructure --startup-project src/EventApp.Api --context BookingsDbContext
dotnet ef database update --project src/Modules/Payments/Payments.Infrastructure --startup-project src/EventApp.Api --context PaymentsDbContext
dotnet ef database update --project src/Modules/Notifications/Notifications.Infrastructure --startup-project src/EventApp.Api --context NotificationsDbContext
```

### 4. Run the API and workers

```powershell
dotnet run --project src/EventApp.Api
dotnet run --project src/EventApp.Workers
```

The API starts at `http://localhost:5193`.

### 5. Verify the API

```powershell
Invoke-RestMethod http://localhost:5193/healthz
```

## Docker Compose

Run the complete local environment, including the API, workers, SQL Server, Redis, and RabbitMQ:

```powershell
docker compose up --build
```

| Service | Port | Purpose |
|---|---:|---|
| API | 8080 | ASP.NET Core API host |
| SQL Server | 1433 | Module-owned relational data |
| Redis | 6379 | Cache and temporary seat holds |
| RabbitMQ | 5672 | Integration-event broker |
| RabbitMQ Management | 15672 | Queue inspection UI |

## API Documentation

In Development mode, Scalar provides the current interactive endpoint documentation:

- Scalar UI: `http://localhost:5193/scalar/v1`
- OpenAPI JSON: `http://localhost:5193/openapi/v1.json`
- Detailed endpoint behavior: [`docs/API.md`](docs/API.md)

The API includes identity, venue/seat administration, event search and lifecycle management, event inventory, booking creation/cancellation, simulated payments, and user notifications.

## Development Seed Data

In Development mode, startup seeds an admin user, a regular user, a venue with seats, draft and published events, and event-seat inventory. The seed process is idempotent.

| Entity | Email | Password | Role |
|---|---|---|---|
| Admin User | `admin@eventapp.dev` | `Password123!` | Admin |
| Regular User | `user@eventapp.dev` | `Password123!` | User |

## Testing

The solution includes focused unit tests plus architecture and integration tests covering module boundaries, validators, domain rules, SQL Server constraints and row-version concurrency, booking persistence, Redis holds and fallback behavior, cache behavior, RabbitMQ publishing, migrations, and payment idempotency.

```powershell
dotnet test EventApp.slnx
```

## Documentation

- [`docs/Architecture.md`](docs/Architecture.md) - modular-monolith boundaries and messaging design
- [`docs/DB&ERD.md`](docs/DB&ERD.md) - data model, relationships, indexes, and concurrency tokens
- [`docs/Requirements&BusinessRules.md`](docs/Requirements&BusinessRules.md) - functional requirements and booking rules
- [`docs/API.md`](docs/API.md) - endpoint contracts and response behavior
- [`docs/Roadmap.md`](docs/Roadmap.md) - implementation roadmap and remaining hardening work
