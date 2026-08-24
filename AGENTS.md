# EventBookingAPI Agent Guide

## Current State

- `EventApp.slnx` contains a .NET 10 modular monolith with isolated Identity, Events, Venues, Bookings, Payments, and Notifications modules.
- The API host (`EventApp.Api`) and worker host (`EventApp.Workers`) start successfully with module registration seams in place.
- Module domains are populated with entities, DbContexts, migrations, and business logic through Phase 5.
- Docker Compose provides local SQL Server, Redis, and RabbitMQ. The API is horizontally ready and stateless.
- Treat `docs/` as the implementation blueprint, not as a description of existing code. Completed roadmap phases are checked in `docs/Roadmap.md`.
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

## API Documentation (Scalar / OpenAPI)

- Every API endpoint must have OpenAPI metadata so Scalar can display it.
- Use `.WithName()` for a unique operation ID.
- Use `.WithSummary()` for a short human-readable title.
- Use `.WithDescription()` for detailed behavior and constraints.
- Use `.Produces<T>()` and `.Produces(statusCode)` for every possible HTTP response.
- Scalar UI is available at `/scalar/v1` in Development.
- OpenAPI JSON is available at `/openapi/v1.json` in Development.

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
- Each repository, unit of work, and abstraction interface must live in its own dedicated file. Never colocate multiple classes or interfaces in a single file.
- Example structure:
  ```
  <Module>.Domain/
    Entities/
      Booking.cs
      BookingItem.cs
    Enums/
      BookingStatus.cs
      EventSeatStatus.cs
  <Module>.Application/
    Abstractions/
      IBookingRepository.cs
      IBookingsUnitOfWork.cs
      IBookingEventSeatRepository.cs
  <Module>.Infrastructure/
    Persistence/
      Repositories/
        BookingRepository.cs
        BookingsUnitOfWork.cs
        BookingEventSeatRepository.cs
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

## CQRS Pattern

Every module uses CQRS through MediatR. Commands change state, queries read state.

### Structure

Each module's Application project is organized as:

```
<Module>.Application/
  Commands/
    Register/
      RegisterUserCommand.cs          (request record)
      RegisterUserCommandValidator.cs (FluentValidation)
      RegisterUserCommandHandler.cs   (handler with ILogger<T>)
    Login/
      LoginCommand.cs
      LoginCommandValidator.cs
      LoginCommandHandler.cs
  Queries/
    GetProfile/
      GetProfileQuery.cs
      GetProfileQueryValidator.cs
      GetProfileQueryHandler.cs
```

### Rules

- **Commands** modify persistent state. Each command handler must call the unit of work `SaveChangesAsync` exactly once after the state change succeeds.
- **Queries** never modify state. Query handlers must never call `SaveChangesAsync`.
- Handlers log meaningful state transitions with injected `ILogger<T>`. Use structured message templates, never string interpolation or sensitive data.
- Endpoints are thin: they map HTTP to a command/query and send it via `ISender`. No business logic in endpoints.
- Every request-bearing command or query must have a FluentValidation validator.
- Do not put validation logic in handlers or domain entities for cross-cutting validation rules.

### Example Command

```csharp
public record RegisterUserCommand(
    string Name,
    string Email,
    string Password) : IRequest<AuthResponse>;
```

### Example Handler

```csharp
public class RegisterUserCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IIdentityUnitOfWork unitOfWork,
    ILogger<RegisterUserCommandHandler> logger)
    : IRequestHandler<RegisterUserCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(
        RegisterUserCommand request,
        CancellationToken cancellationToken)
    {
        var user = User.Create(...);
        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Identity user {UserId} registered with role {Role}",
            user.Id,
            user.Role);

        return new AuthResponse(...);
    }
}
```

### Example Validator

```csharp
public class RegisterUserCommandValidator
    : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8);
    }
}
```

### Unit of Work

- Each module has its own `I<Module>UnitOfWork` with a single `SaveChangesAsync(CancellationToken)` method.
- Implementations delegate to `DbContext.SaveChangesAsync`.
- Use a unit of work for commands that change state. Read-only operations (queries, login) do not use it.

### FluentValidation Pipeline

- Register FluentValidation validators via assembly scanning.
- Register a MediatR `IPipelineBehavior<TRequest, TResponse>` that runs all validators before the handler.
- On validation failure, return a `ValidationException` (or similar) caught by global exception handling and mapped to `400 Bad Request`.
- Validators run before the handler; the handler never sees invalid input.

### Assembly Markers for Module Registration

Each module's Application project must have an empty static marker class:

```csharp
namespace Identity.Application;

public static class IdentityApplicationAssemblyMarker;
```

Use the marker to obtain the Application assembly for MediatR and FluentValidation scanning:

```csharp
var applicationAssembly = typeof(IdentityApplicationAssemblyMarker).Assembly;

services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(applicationAssembly));

services.AddValidatorsFromAssembly(applicationAssembly);
```

Do **not** use `Assembly.GetExecutingAssembly()` — it returns the Api assembly, not the Application assembly where handlers and validators live. Do **not** use a specific command/query type — it works but obscures the intent. The marker makes it explicit that the entire Application layer is scanned.

Each Application project gets its own marker:
- `IdentityApplicationAssemblyMarker`
- `EventsApplicationAssemblyMarker`
- `VenuesApplicationAssemblyMarker`
- `BookingsApplicationAssemblyMarker`
- `PaymentsApplicationAssemblyMarker`
- `NotificationsApplicationAssemblyMarker`

## Logging in Handlers

- Inject `ILogger<THandler>` into every command/query handler.
- Log only meaningful state transitions after persistence succeeds. Examples:
  - User registered: `Identity user {UserId} registered with role {Role}`
  - Login succeeded: `Identity user {UserId} logged in as {Role}`
  - Profile updated: `Identity user {UserId} profile updated`
- Never log: passwords, password hashes, email addresses, JWT tokens, connection strings, or secrets.
- Use structured message templates with named parameters, not string interpolation.
- Error cases (invalid credentials, duplicate email) are expected business failures and are logged at `Warning` level only when they indicate a system issue. Normal auth failures are not logged.

## Exception Handling

- Use a single global `IExceptionHandler` registered in `EventApp.Api` via `AddExceptionHandler<GlobalExceptionHandler>()`.
- Map all exceptions to RFC 9457 `ProblemDetails` responses with the correct HTTP status code.
- Expected business failures use typed application exceptions defined in `EventApp.SharedKernel`:
  - `ConflictException` -> **409 Conflict** (e.g., duplicate email)
  - `InvalidCredentialsException` -> **401 Unauthorized** (e.g., wrong password)
  - `NotFoundException` -> **404 Not Found** (e.g., entity not found)
  - `ValidationException` (FluentValidation) -> **400 Bad Request** with per-field errors
- Unexpected/unhandled exceptions map to **500 Internal Server Error** with a safe generic message.
- Log unexpected exceptions once at the global handler boundary. Do not log-and-rethrow.
- Never expose internal error details, stack traces, or connection strings in responses.

## Unit Tests

All domain entities and FluentValidation validators must have focused unit tests under `/tests/UnitTests`.

When adding or modifying:
- Domain entity methods (state transitions, invariants, business rules) — add or update domain unit tests.
- FluentValidation validators — add or update validator unit tests.
- Keep tests independent of infrastructure (no EF Core, no databases, no HTTP).
- Use `xUnit` and `FluentValidation` test patterns already established in `UnitTests.csproj`.

Unit test project structure:
```
tests/UnitTests/
  UnitTests.csproj
  IdentityValidatorTests.cs
  EventsDomainTests.cs
  BookingsDomainTests.cs
  VenuesDomainTests.cs
  BookingsValidatorTests.cs
  ValidatorTests.cs
```

Domain test coverage targets:
- `Event` entity: `Create`, `UpdateDetails` (draft vs non-draft), `Publish` (valid, non-draft, past dates, wrong ordering), `Cancel` (valid, already cancelled, completed), `Complete` (valid, non-published).
- `Booking` entity: `Create`, `AddItem`/total recalculation, `SetStatus`, `SetReservedUntil`, `CancelPending` (valid, expired, wrong status), `ExpirePending` (valid, not expired, no expiry, wrong status).
- `EventSeat` entity: `Create`, `Reserve` (valid, non-available), `Release` (valid, non-reserved), `SetStatus`.
- `BookingItem` entity: `Create`.
- `OutboxMessage` entity: `Create`, `MarkProcessed`, `MarkFailed`.
- `Venue` entity: `Create`, `UpdateDetails`.
- `Seat` entity: `Create`, `UpdateDetails`.

Validator test coverage targets (all fields: empty, null, max length, invalid format):
- `RegisterUserCommandValidator`: Name, Email, Password.
- `LoginCommandValidator`: Email, Password.
- `UpdateProfileCommandValidator`: UserId, Name.
- `GetProfileQueryValidator`: UserId.
- `CreateVenueCommandValidator`: Name, Address.
- `UpdateVenueCommandValidator`: VenueId, Name, Address.
- `AddSeatsCommandValidator`: VenueId, Seats (empty, max 5000, child rules).
- `UpdateSeatCommandValidator`: VenueId, SeatId, child rules.
- `DeleteSeatCommandValidator`: VenueId, SeatId.
- `CreateEventCommandValidator`: VenueId, Name, Description, BookingClosesAt < StartsAt.
- `UpdateEventCommandValidator`: EventId, Name, Description, BookingClosesAt < StartsAt.
- `CreateBookingCommandValidator`: UserId, EventId, EventSeatIds (empty, empty GUID, duplicates).
- `CancelBookingCommandValidator`: UserId, BookingId.
- `ProvisionInventoryCommandValidator`: EventId, VenueId, Seats (empty, zero price, duplicates).
