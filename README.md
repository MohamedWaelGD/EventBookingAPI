# Event Booking API

![Hero Image](assets/hero-image.png)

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
    Client["Web / Mobile Client"] --> API["ASP.NET Core API"]

    subgraph Modules["Business Modules"]
        direction TB
        Identity["Identity"]
        Events["Events & Venues"]
        Bookings["Bookings"]
        Payments["Payments"]
        Notifications["Notifications"]
    end

    API --> Identity
    API --> Events
    API --> Bookings
    API --> Payments
    API --> Notifications

    Identity --> SQL[("SQL Server")]
    Events --> SQL
    Bookings --> SQL
    Payments --> SQL
    Notifications --> SQL

    Events -. "Cache" .-> Redis[("Redis")]
    Bookings -. "Temporary seat holds" .-> Redis

    Bookings --> Outbox["Transactional Outbox"]
    Payments --> Outbox
    Outbox --> Workers["Background Workers"]
    Workers <--> Rabbit[("RabbitMQ")]
    Rabbit --> Notifications 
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
    autonumber
    actor Client
    participant Booking as Booking Module
    participant Data as Redis + SQL Server
    participant Payment as Payment Module
    participant Messaging as Outbox + RabbitMQ

    Client->>Booking: Select seats and create booking
    Booking->>Data: Atomically acquire temporary holds
    Data-->>Booking: Holds acquired

    Booking->>Data: Save booking, items and reserved seats
    Data-->>Booking: Commit with RowVersion validation
    Booking-->>Client: Return booking and expiry time

    Client->>Payment: Pay using Idempotency-Key
    Payment->>Booking: Atomically claim booking
    Booking-->>Payment: Claim succeeded

    Payment->>Data: Save payment and outbox message
    Data-->>Payment: Transaction committed
    Payment-->>Client: Return payment result

    Messaging->>Data: Claim pending outbox message
    Data-->>Messaging: Return message with lease
    Messaging->>Messaging: Publish payment event

    Messaging->>Booking: Deliver payment result
    Booking->>Data: Confirm booking and mark seats booked
    Booking->>Messaging: Save notification event 
```

### Concurrency Model

Two users can request the same seat at nearly the same time. Redis provides a fast all-or-nothing temporary hold for all seats in a request. The Lua script releases any partial acquisition if even one seat is held.

Redis is not trusted to decide the final outcome. `EventSeat` rows are uniquely identified by `(EventId, SeatId)` and include a SQL Server `rowversion` concurrency token. If two requests load the same available seat, only one update can save with the version it originally read; the other save is rejected by EF Core concurrency control. The database transaction also ensures that multi-seat booking state is committed entirely or not at all.

### Concurrent Seat Reservation

```mermaid
sequenceDiagram
    autonumber
    actor UserA as User A
    actor UserB as User B
    participant Redis
    participant SQL as SQL Server
    participant API as Booking API

    par User A requests Seat 12
        UserA->>API: Reserve Seat 12
    and User B requests Seat 12
        UserB->>API: Reserve Seat 12
    end

    API->>Redis: Acquire atomic temporary hold
    Redis-->>API: One request wins the hold

    API->>SQL: Update EventSeat using RowVersion
    SQL-->>API: First update succeeds

    API->>SQL: Competing update with old RowVersion
    SQL-->>API: Concurrency conflict

    API-->>UserA: Booking confirmed
    API-->>UserB: Seat is no longer available
```

```mermaid
flowchart TB
    Start["Two users request the same seat"] --> Redis["Redis atomic seat hold"]

    Redis --> Winner["One request acquires the hold"]
    Redis --> Rejected["Other request is rejected quickly"]

    Winner --> SQL["SQL update with RowVersion"]
    SQL --> Valid{"RowVersion still valid?"}

    Valid -- "Yes" --> Confirm["Commit booking transaction"]
    Valid -- "No" --> Conflict["Return concurrency conflict"]

    Rejected --> Retry["Choose another seat or retry"]
    Confirm --> Success["Seat successfully reserved"] 
```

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

### Outbox and Inbox Reliability

```mermaid
sequenceDiagram
    autonumber
    participant API
    participant SQL as SQL Server
    participant Worker as Outbox Worker
    participant Rabbit as RabbitMQ
    participant Consumer

    API->>SQL: Save business data
    API->>SQL: Save outbox message
    Note over API,SQL: Same database transaction

    Worker->>SQL: Claim pending message with lease
    SQL-->>Worker: Return outbox message

    Worker->>Rabbit: Publish persistent message
    Rabbit-->>Worker: Publisher confirmation
    Worker->>SQL: Mark outbox as published

    Rabbit->>Consumer: Deliver message
    Consumer->>SQL: Check ConsumerName and MessageId

    alt Message was not processed
        Consumer->>SQL: Apply business changes
        Consumer->>SQL: Save inbox record
        Consumer-->>Rabbit: Acknowledge message
    else Duplicate message
        Consumer-->>Rabbit: Acknowledge without repeating work
    end
```

```mermaid
flowchart TB
    Request["Business operation"] --> Transaction["Database Transaction"]

    Transaction --> Business["Business Data"]
    Transaction --> Outbox["Outbox Message"]

    Outbox --> Worker["Outbox Worker"]
    Worker --> Rabbit[("RabbitMQ")]
    Rabbit --> Consumer["Message Consumer"]

    Consumer --> Inbox{"MessageId exists in Inbox?"}
    Inbox -- "No" --> Process["Apply side effects"]
    Process --> Save["Save Inbox record"]
    Inbox -- "Yes" --> Skip["Skip duplicate work"]

    Save --> Ack["Acknowledge message"]
    Skip --> Ack 
```

### Failure and Recovery Scenarios

```mermaid
flowchart TB
    Failure{"Which component failed?"}

    Failure --> Redis["Redis unavailable"]
    Failure --> Rabbit["RabbitMQ unavailable"]
    Failure --> Worker["Worker stopped"]
    Failure --> Consumer["Consumer failed"]
    Failure --> Duplicate["Duplicate request or message"]

    Redis --> DBFallback["Use SQL Server fallback"]
    DBFallback --> MoreContention["Correct result with more DB contention"]

    Rabbit --> Pending["Keep message pending in Outbox"]
    Pending --> PublishRetry["Retry after RabbitMQ recovers"]

    Worker --> Lease["Wait for outbox lease to expire"]
    Lease --> Reclaim["Another worker reclaims message"]

    Consumer --> DelayedRetry["Send to delayed retry queue"]
    DelayedRetry --> RetryLimit{"Retry limit reached?"}
    RetryLimit -- "No" --> Redeliver["Redeliver message"]
    RetryLimit -- "Yes" --> DLQ["Move message to DLQ"]

    Duplicate --> Idempotency["Check Idempotency-Key or Inbox"]
    Idempotency --> Original["Return original result or skip duplicate"] 
```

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
