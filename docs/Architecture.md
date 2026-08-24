<aside>
🏗️

The application will be built as a **Modular Monolith**: one deployable .NET application, but divided into strongly isolated business modules with clear boundaries.

</aside>

## Architecture Goals

- Keep deployment simple with a single application.
- Separate business capabilities into independent modules.
- Prevent modules from directly accessing each other's internal implementation.
- Keep the design ready for a future extraction into microservices if needed.
- Practice EF Core, Redis caching, RabbitMQ, background workers, transactions, concurrency, and the Outbox Pattern.

## High-Level Architecture

```mermaid
flowchart TB
    Client["Client / Frontend"] --> API["ASP.NET Core API"]

    API --> Identity["Identity Module"]
    API --> Events["Events Module"]
    API --> Venues["Venues Module"]
    API --> Bookings["Bookings Module"]
    API --> Payments["Payments Module"]
    API --> Notifications["Notifications Module"]

    Identity --> DB[("SQL Database")]
    Events --> DB
    Venues --> DB
    Bookings --> DB
    Payments --> DB
    Notifications --> DB

    Events --> Redis[("Redis")]
    Bookings --> Redis

    Bookings --> MQ["RabbitMQ"]
    Payments --> MQ
    Notifications --> MQ

    MQ --> Workers["Background Workers"]
    Workers --> DB
```

## Proposed Modules

| Module | Responsibility |
| --- | --- |
| Identity | Users, authentication, authorization, roles and permissions. |
| Events | Events, event schedules, publishing and event information. |
| Venues | Venues, sections, physical seats and venue layouts. |
| Bookings | Seat reservations, bookings, booking items, expiration and concurrency handling. |
| Payments | Payment records, payment status and payment processing workflow. |
| Notifications | Email/SMS/in-app notification processing. |

## Solution Structure

```
EventApp.sln

src/
├── EventApp.Api/
│   ├── Program.cs
│   ├── Middleware/
│   └── Configuration/
│
├── BuildingBlocks/
│   ├── EventApp.SharedKernel/
│   ├── EventApp.Infrastructure/
│   └── EventApp.Contracts/
│
├── Modules/
│   ├── Identity/
│   │   ├── Identity.Domain/
│   │   ├── Identity.Application/
│   │   ├── Identity.Infrastructure/
│   │   └── Identity.Api/
│   │
│   ├── Events/
│   │   ├── Events.Domain/
│   │   ├── Events.Application/
│   │   ├── Events.Infrastructure/
│   │   └── Events.Api/
│   │
│   ├── Venues/
│   │   ├── Venues.Domain/
│   │   ├── Venues.Application/
│   │   ├── Venues.Infrastructure/
│   │   └── Venues.Api/
│   │
│   ├── Bookings/
│   │   ├── Bookings.Domain/
│   │   ├── Bookings.Application/
│   │   ├── Bookings.Infrastructure/
│   │   └── Bookings.Api/
│   │
│   ├── Payments/
│   │   ├── Payments.Domain/
│   │   ├── Payments.Application/
│   │   ├── Payments.Infrastructure/
│   │   └── Payments.Api/
│   │
│   └── Notifications/
│       ├── Notifications.Domain/
│       ├── Notifications.Application/
│       ├── Notifications.Infrastructure/
│       └── Notifications.Api/
│
└── EventApp.Workers/

tests/
├── UnitTests/
├── IntegrationTests/
└── ArchitectureTests/
```

## Internal Module Structure

Each module follows the same internal layering.

```mermaid
flowchart LR
    Api["API"] --> Application["Application"]
    Application --> Domain["Domain"]
    Infrastructure["Infrastructure"] --> Application
    Infrastructure --> Domain
```

### Domain

Contains:

- Entities
- Value Objects
- Domain Events
- Business Rules
- Domain Services

The Domain project should not depend on EF Core, Redis, RabbitMQ, ASP.NET Core, or another module's infrastructure.

### Application

Contains:

- Commands
- Queries
- Handlers
- DTOs
- Validators
- Interfaces / abstractions
- Use cases

Application coordinates business operations but does not know infrastructure implementation details.

### Infrastructure

Contains:

- EF Core `DbContext`
- Entity configurations
- Repository implementations where needed
- Redis implementations
- RabbitMQ publishers/consumers
- Outbox persistence
- External service implementations

### API

Contains:

- Endpoints / Controllers
- Module registration
- Request/response contracts
- Authorization policies

## Module Communication

Modules should **not directly query another module's tables or DbContext**.

Use two communication styles:

### Synchronous Communication

Use public application contracts when an immediate response is required.

Example:

```
Bookings Module
      ↓
IEventAvailabilityService
      ↓
Events Module
```

Keep synchronous module APIs small and explicit.

### Asynchronous Communication

Use integration events for workflows that do not require an immediate response.

```mermaid
sequenceDiagram
    participant B as Bookings
    participant Q as RabbitMQ
    participant P as Payments
    participant N as Notifications

    B->>Q: BookingCreated
    Q->>P: BookingCreated
    P->>Q: PaymentCompleted
    Q->>B: PaymentCompleted
    Q->>N: PaymentCompleted
```

Example integration events:

- `BookingCreatedIntegrationEvent`
- `BookingExpiredIntegrationEvent`
- `PaymentCompletedIntegrationEvent`
- `PaymentFailedIntegrationEvent`
- `EventUpdatedIntegrationEvent`

## Database Strategy

Start with **one physical SQL database**, but keep ownership separated by module.

Recommended schema ownership:

```
identity.Users
identity.Roles

events.Events
events.EventSchedules

venues.Venues
venues.Sections
venues.Seats

bookings.EventSeats
bookings.Bookings
bookings.BookingItems

payments.Payments

notifications.Notifications

messaging.OutboxMessages (per module: bookings, payments)
messaging.InboxMessages (per module: payments, notifications)
```

Each module should preferably own its own `DbContext`.

Example:

```
IdentityDbContext
EventsDbContext
VenuesDbContext
BookingsDbContext
PaymentsDbContext
NotificationsDbContext
```

This keeps module ownership clear even while all contexts use the same SQL Server/PostgreSQL instance.

## EF Core Boundaries

- A module only maps entities that it owns.
- Do not create navigation properties across module boundaries.
- Store foreign IDs from another module as scalar IDs when necessary.
- Use application services or integration events to obtain external module information.
- Each module owns its own migrations.

Example:

```
Bookings.Booking
- Id
- UserId        ← Identity module reference
- EventId       ← Events module reference
- Status
- TotalPrice
```

`Booking` should not have an EF navigation property such as `Booking.User` mapped to the Identity module.

## Redis Architecture

Use Redis only where it provides a clear performance or coordination benefit.

```
Redis
├── Event Details Cache
├── Event Search Cache
├── Seat Availability Cache
├── Reservation TTL
└── Distributed Lock / Coordination if required
```

Initial ownership:

- Events module → event cache.
- Bookings module → seat availability and reservation TTL.

## RabbitMQ Architecture

RabbitMQ is the integration layer for asynchronous communication.

```
Modules
   ↓
OutboxMessages (same EF transaction as business state)
   ↓
Outbox Publisher Worker (lease-based polling)
   ↓
RabbitMQ (direct exchange: eventapp)
   ↓
Processing Queues (booking.created, payment.process, notification.send, ...)
   ↓
Consumers (manual ack, prefetch, idempotent)
   ↓
Inbox / Processed-Message Tracking
```

### Queue Topology

Each processing queue has associated retry queues and a dead-letter queue:

```
booking.created          ← Bookings module publishes here
booking.created.retry.1  ← TTL 10s, dead-letters back to booking.created
booking.created.retry.2  ← TTL 60s
booking.created.retry.3  ← TTL 5m
booking.created.dlq      ← Final dead-letter queue for operator investigation

payment.process          ← PaymentsConsumer listens here (receives BookingCreated)
payment.process.retry.1
payment.process.retry.2
payment.process.retry.3
payment.process.dlq

notification.send        ← NotificationsConsumer listens here (receives PaymentCompleted)
notification.send.retry.1
notification.send.retry.2
notification.send.retry.3
notification.send.dlq

payment.completed        ← (reserved for future PaymentCompleted outbox)
payment.failed           ← (reserved for future PaymentFailed outbox)
booking.expired          ← Bookings module publishes BookingExpired here
```

### Consumer Behavior

- **Manual acknowledgment**: consumers only ack after successful processing
- **Prefetch**: QoS set to 5 to bound in-flight work
- **Retry with backoff**: failed messages go to TTL retry queues (10s, 60s, 5m)
- **Dead-letter queues**: messages exceeding retry limit land in DLQ for investigation
- **Idempotent processing**: inbox tables prevent duplicate side effects from redelivered messages

## Outbox Pattern

Database changes and outgoing messages must be committed together.

```mermaid
flowchart LR
    Request["Create Booking"] --> TX["EF Core Transaction"]
    TX --> Booking["Insert Booking"]
    TX --> Outbox["Insert Outbox Message"]
    Booking --> Commit["Commit"]
    Outbox --> Commit
    Commit --> Worker["Outbox Worker"]
    Worker --> Rabbit["RabbitMQ"]
```

This prevents the situation where the booking is saved but publishing `BookingCreated` fails.

## Background Workers

`EventApp.Workers` will host recurring/background processing such as:

- Outbox publishing (OutboxPublisherWorker - polls pending messages, publishes to RabbitMQ, handles lease recovery)
- Payment processing consumers (PaymentsConsumer - processes BookingCreated events)
- Reservation expiration (ExpirationWorker - expires stale pending bookings)
- Notification consumers (NotificationsConsumer - processes PaymentCompleted events)

Workers can reference module application/infrastructure projects while respecting module boundaries.

## Request Example — Create Booking

```mermaid
sequenceDiagram
    participant U as User
    participant API as API
    participant B as Booking Module
    participant R as Redis
    participant DB as SQL DB
    participant O as Outbox Worker
    participant MQ as RabbitMQ

    U->>API: POST /bookings
    API->>B: CreateBookingCommand
    B->>R: Check reservation / availability
    B->>DB: Begin transaction
    B->>DB: Create booking + items
    B->>DB: Add BookingCreated OutboxMessage
    B->>DB: Commit
    B-->>API: Booking Created
    API-->>U: 201 Created
    O->>DB: Read pending OutboxMessages
    O->>MQ: Publish BookingCreated
```

## Dependency Rules

```
Domain
↑
Application
↑          ↑
API    Infrastructure
```

Rules:

- Domain depends on nothing external.
- Application depends on Domain.
- Infrastructure depends on Application + Domain.
- API depends on Application and Infrastructure only for composition/registration.
- One module must never reference another module's Infrastructure or Domain project directly.
- Cross-module contracts belong in explicit contracts/public API assemblies.

## Shared Building Blocks

Keep shared code intentionally small.

`EventApp.SharedKernel` may contain:

- `Entity`
- `AggregateRoot`
- `Result`
- Domain event abstractions
- Common exceptions

`EventApp.Contracts` may contain:

- Integration event contracts
- Public cross-module contracts

`EventApp.Infrastructure` may contain generic technical infrastructure such as:

- RabbitMQ connection setup
- Redis connection setup
- Observability
- Clock abstraction

Do **not** move business logic into SharedKernel just because several modules need something similar.

## Architecture Enforcement

Add architecture tests to verify boundaries.

Examples:

- Domain projects cannot reference Infrastructure.
- Domain projects cannot reference ASP.NET Core.
- Modules cannot reference another module's Infrastructure.
- Bookings cannot directly reference Payments.Domain.
- Controllers cannot contain business logic.

A library such as `NetArchTest` can be used for these rules.

## Deployment Model

Initially deploy as:

```
Docker Compose
├── event-app-api
├── event-app-workers
├── sql-database
├── redis
└── rabbitmq
```

The API remains a **single modular monolith**, while workers run as a separate process for background execution.

## Future Evolution

If one module later needs independent scaling or deployment, its clean boundary makes extraction easier.

```
Modular Monolith
      ↓
Heavy Notifications workload
      ↓
Extract Notifications Module
      ↓
Independent Notification Service
```

The goal is **not** to build microservices now. The goal is to maintain microservice-like boundaries while keeping the operational simplicity of a monolith.

## Logging & Observability with Serilog

Serilog is a required cross-cutting infrastructure component for the application. Logging must be **structured**, searchable, correlated across requests and background processing, and consistent across all modules.

### Logging Ownership

`EventApp.Infrastructure` owns the shared Serilog configuration and enrichers. Individual modules log through `ILogger<T>` and should not create their own Serilog pipelines.

Recommended structure:

```
EventApp.Infrastructure/
└── Observability/
    ├── Logging/
    │   ├── SerilogConfiguration.cs
    │   ├── CorrelationIdMiddleware.cs
    │   └── LoggingExtensions.cs
    └── HealthChecks/
```

### Required Log Context

Every relevant log event should include structured properties where available:

- `CorrelationId`
- `RequestId`
- `UserId`
- `Module`
- `Operation`
- `EntityId` / aggregate identifier
- `MessageId` for RabbitMQ messages
- `EventType`
- `ElapsedMs`

Example:

```csharp
logger.LogInformation(
    "Booking {BookingId} created for user {UserId}",
    booking.Id,
    userId);
```

Avoid string interpolation such as:

```csharp
logger.LogInformation($"Booking {booking.Id} created");
```

Structured message templates must be used so fields remain queryable.

### Request Logging

ASP.NET Core requests should use Serilog request logging.

The request pipeline should capture:

```
HTTP Request
   ↓
Correlation ID Middleware
   ↓
Serilog Request Logging
   ↓
Authentication / Authorization
   ↓
Module Endpoint
   ↓
Application Handler
```

Log request method, route, status code, elapsed time and correlation ID. Do not log passwords, access tokens, payment secrets or other sensitive values.

### Module Context

Each module should enrich logs with its module name.

Examples:

```
Module = Identity
Module = Events
Module = Venues
Module = Bookings
Module = Payments
Module = Notifications
```

This allows filtering logs by business module while keeping a single application process.

### RabbitMQ & Background Worker Logging

Correlation must continue across asynchronous boundaries.

```
HTTP Request
CorrelationId = abc123
      ↓
BookingCreatedIntegrationEvent
CorrelationId = abc123
MessageId = msg-456
      ↓
RabbitMQ
      ↓
Payment Consumer
CorrelationId = abc123
MessageId = msg-456
```

Consumers should log:

- Message received
- Message ID
- Correlation ID
- Consumer/module name
- Processing duration
- Retry attempt
- Processing success/failure
- Dead-letter decision

The same correlation ID should be propagated through Outbox messages and integration events whenever possible.

### EF Core Logging

EF Core diagnostics should integrate with the application logging pipeline, but production log levels must avoid excessive SQL noise.

Recommended approach:

- Development → allow useful EF Core SQL/debug logging.
- Production → normally keep EF Core at `Warning` or a carefully selected `Information` level.
- Log slow database operations explicitly.
- Never enable sensitive-data logging in production.

### Log Levels

Use levels consistently:

| Level | Usage |
| --- | --- |
| Debug | Development diagnostics and detailed internal flow. |
| Information | Important successful business/application operations. |
| Warning | Unexpected situations that are recoverable, retries, cache failures, slow operations. |
| Error | Failed operations requiring investigation. |
| Fatal | Application startup failure or unrecoverable process-level failure. |

### Serilog Sinks

Initial environments:

```
Development
├── Console
└── Rolling File optional

Production
├── Console structured logs
└── Centralized log platform
```

A centralized sink can later target Seq, Elasticsearch/OpenSearch, Grafana Loki, Application Insights, or another observability platform without changing module business code.

For local learning, **Seq** is a good companion to Serilog because structured properties, correlation IDs and exceptions can be queried easily.

### Exception Logging

Unhandled exceptions should be logged once at the application boundary through global exception handling middleware.

Do not repeatedly log and rethrow the same exception at every layer because this creates duplicate noise.

Expected business failures such as unavailable seats or invalid booking state should normally return domain/application errors rather than being logged as application exceptions.

### Logging Rules

- Use `ILogger<T>` inside application code.
- Configure Serilog only in the composition/infrastructure layer.
- Prefer structured properties over text-only messages.
- Never log credentials, tokens, card details or sensitive personal information.
- Preserve correlation IDs across API → Outbox → RabbitMQ → Consumer flows.
- Log significant state transitions such as booking created, expired, payment succeeded and payment failed.
- Avoid logging every trivial method entry/exit.
- Include exceptions with the structured log event instead of manually serializing stack traces.

### Updated Cross-Cutting Architecture

```mermaid
flowchart TB
    API["ASP.NET Core API"] --> Modules["Business Modules"]
    Workers["Background Workers"] --> Modules

    API --> Logging["Serilog / ILogger"]
    Modules --> Logging
    Workers --> Logging

    Logging --> Console["Console"]
    Logging --> Central["Centralized Logs / Seq"]

    API --> Redis[("Redis")]
    Modules --> DB[("SQL Database")]
    Modules --> MQ["RabbitMQ"]
    Workers --> MQ

    API -. CorrelationId .-> Logging
    MQ -. MessageId + CorrelationId .-> Logging
```

Logging is considered part of the application's **observability architecture**, not an optional feature added at the end.
