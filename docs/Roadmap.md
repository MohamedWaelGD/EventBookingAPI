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

- [ ]  Add Redis infrastructure
- [ ]  Cache event details
- [ ]  Cache event search results where useful
- [ ]  Cache seat availability carefully
- [ ]  Add cache expiration / TTL
- [ ]  Implement cache invalidation
- [ ]  Define behavior when Redis is unavailable

## Phase 7 — Temporary Seat Holds

- [ ]  Implement temporary seat reservations
- [ ]  Add reservation expiration time
- [ ]  Store short-lived reservation state with Redis
- [ ]  Release expired seats
- [ ]  Prevent overlapping reservations
- [ ]  Test reservation race conditions

## Phase 8 — RabbitMQ & Messaging

- [ ]  Add RabbitMQ infrastructure
- [ ]  Define integration events
- [ ]  Publish booking events
- [ ]  Create message consumers
- [ ]  Add notification processing
- [ ]  Add payment-processing simulation
- [ ]  Separate synchronous and asynchronous workflows

## Phase 9 — Reliable Messaging

- [ ]  Implement retry policies
- [ ]  Add Dead Letter Queues
- [ ]  Implement idempotent consumers
- [ ]  Add Inbox / processed-message tracking
- [ ]  Implement the Outbox Pattern
- [ ]  Publish Outbox messages using a background worker
- [ ]  Test duplicate and failed message scenarios

## Phase 10 — Payments

- [ ]  Implement payment records and statuses
- [ ]  Add mock payment provider
- [ ]  Handle payment success
- [ ]  Handle payment failure
- [ ]  Confirm bookings after successful payment
- [ ]  Release seats after failed or expired payment
- [ ]  Protect payment processing from duplicate requests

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
