<aside>
🎯

Build the Event Booking API as a **Modular Monolith** while using AI heavily for implementation. The focus is on understanding architecture, EF Core, caching, messaging, failure scenarios, and code review rather than manually typing every line.

</aside>

## Phase 1 — Project Foundation

- [x]  Create the .NET solution and projects
- [x]  Set up the Modular Monolith structure
- [x]  Define module boundaries
- [x]  Add common abstractions and shared building blocks
- [x]  Configure dependency injection and configuration
- [x]  Add Docker Compose for local dependencies

## Phase 2 — Database & EF Core Foundation

- [x]  Create entities from the ERD
- [x]  Configure entity relationships with Fluent API
- [x]  Create module DbContexts
- [x]  Add migrations
- [x]  Seed development data
- [x]  Add indexes and constraints
- [x]  Practice projections, pagination, and query optimization

## Phase 3 — Identity & Users

- [x]  Implement registration and login
- [x]  Add JWT authentication
- [x]  Add roles and authorization
- [x]  Implement user profile APIs
- [x]  Protect admin endpoints

## Phase 4 — Venue & Event Management

- [x]  Implement venue management
- [x]  Implement seat layout management
- [x]  Implement event creation and management
- [x]  Create event-seat inventory
- [x]  Implement event search and filtering
- [x]  Add pagination and sorting

## Phase 5 — Booking Core

- [x]  Implement seat availability queries
- [x]  Implement seat reservation
- [x]  Implement booking creation
- [x]  Implement booking cancellation
- [x]  Add booking status lifecycle
- [x]  Add database transactions
- [x]  Handle concurrent seat reservations
- [x]  Add optimistic concurrency control

## Phase 6 — Redis Caching

- [x]  Add Redis infrastructure
- [x]  Cache event details
- [x]  Cache event search results where useful
- [x]  Cache seat availability carefully
- [x]  Add cache expiration / TTL
- [x]  Implement cache invalidation
- [x]  Define behavior when Redis is unavailable

## Phase 7 — Temporary Seat Holds

- [x]  Implement temporary seat reservations
- [x]  Add reservation expiration time
- [x]  Store short-lived reservation state with Redis
- [x]  Release expired seats
- [x]  Prevent overlapping reservations
- [x]  Test reservation race conditions

## Phase 8 — RabbitMQ & Messaging

- [x]  Add RabbitMQ infrastructure
- [x]  Define integration events
- [x]  Publish booking events
- [x]  Create message consumers
- [x]  Add notification processing
- [x]  Add payment-processing simulation
- [x]  Separate synchronous and asynchronous workflows

## Phase 9 — Reliable Messaging

- [x]  Implement retry policies
- [x]  Add Dead Letter Queues
- [x]  Implement idempotent consumers
- [x]  Add Inbox / processed-message tracking
- [x]  Implement the Outbox Pattern
- [x]  Publish Outbox messages using a background worker
- [x]  Test duplicate and failed message scenarios

## Phase 10 — Payments

- [x]  Implement payment records and statuses
- [x]  Add mock payment provider
- [x]  Handle payment success
- [x]  Handle payment failure
- [x]  Confirm bookings after successful payment
- [x]  Retain seats after failed payment until reservation expiry
- [x]  Protect payment processing from duplicate requests
- [x]  Atomically claim booking for payment processing
- [x]  Route payment failure notifications

## Phase 11 — Notifications

- [ ]  Add notification module
- [ ]  Send booking confirmation notifications
- [ ]  Send cancellation notifications
- [ ]  Process notifications asynchronously
- [ ]  Handle notification retries and failures

## Phase 12 — Validation & API Quality

- [x]  Add request validation
- [x]  Add global exception handling
- [x]  Standardize API error responses
- [ ]  Add API versioning if useful
- [x]  Add OpenAPI / Swagger documentation
- [x]  Add health checks

## Phase 13 — Testing

- [ ]  Add domain unit tests
- [ ]  Add application-layer tests
- [ ]  Add EF Core integration tests
- [ ]  Add Redis integration tests
- [ ]  Add RabbitMQ integration tests
- [ ]  Test concurrent bookings
- [ ]  Test duplicate messages
- [ ]  Test cache invalidation
- [ ]  Test failed consumers and retries

## Phase 14 — Observability

- [ ]  Add structured logging
- [ ]  Add correlation IDs
- [ ]  Log queue message IDs and booking IDs
- [ ]  Add metrics for bookings, failures, and retries
- [ ]  Add tracing across important workflows
- [ ]  Create useful health endpoints

## Phase 15 — Performance & Production Hardening

- [ ]  Inspect generated SQL
- [ ]  Detect and fix N+1 queries
- [ ]  Load test event-search endpoints
- [ ]  Load test seat booking
- [ ]  Test high-concurrency booking scenarios
- [ ]  Review indexes
- [ ]  Review cache strategy
- [ ]  Review transaction boundaries
- [ ]  Review messaging guarantees

## Phase 16 — Final Production Setup

- [ ]  Containerize the API
- [ ]  Containerize workers if separated
- [ ]  Configure PostgreSQL / SQL Server
- [ ]  Configure Redis
- [ ]  Configure RabbitMQ
- [ ]  Add environment-specific configuration
- [ ]  Add CI checks
- [ ]  Run full end-to-end scenarios
