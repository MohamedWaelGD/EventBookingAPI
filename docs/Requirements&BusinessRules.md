# Project Goal

Build an event booking API where users can browse events, reserve seats, complete bookings, and receive booking notifications. The project is mainly for practicing **EF Core**, **Redis caching**, and **RabbitMQ messaging** in realistic backend scenarios.

# Functional Requirements

## Users

- Users can register and authenticate.
- Users can view their own bookings.
- Users cannot access or modify another user's bookings.
- Admin users can create and manage events, venues, and seats.

## Events

- Admin can create, update, publish, cancel, and delete events when allowed by business rules.
- Users can list and search published events.
- Users can view event details, venue information, seat availability, date, and pricing.
- Events can have statuses such as `Draft`, `Published`, `Cancelled`, and `Completed`.

## Venues & Seats

- A venue contains one or more seats.
- Each seat belongs to one venue.
- Seats can have sections, rows, numbers, and optional categories such as `Regular`, `VIP`, or `Premium`.
- Seat availability is evaluated per event, not globally for the venue.

## Booking

- An authenticated user can reserve one or more available seats for an event.
- A booking starts in `Pending` status.
- Reserved seats are held temporarily for a configurable period.
- A successful payment confirms the booking.
- An expired reservation releases its seats.
- A user can view the current status of a booking.

## Payments

- The first version may use a simulated payment service.
- Payment processing must not create duplicate successful payments for the same booking.
- Payment result processing should be asynchronous through the queue where appropriate.

## Notifications

- A user receives a notification after important booking events such as confirmation, cancellation, or payment failure.
- Notification processing should happen asynchronously.
- Notification failures must not rollback an already successful booking.

# Business Rules

## Event Rules

1. Only `Published` events are visible for normal booking operations.
2. An event cannot accept reservations after its booking deadline or after the event has started.
3. A cancelled event cannot accept new bookings.
4. Event capacity cannot exceed the number of configured seats in its venue.
5. Existing confirmed bookings must be considered before allowing destructive event changes.

## Seat Reservation Rules

1. A seat can only be actively reserved by one user for the same event at a time.
2. Two concurrent requests for the same seat must never both succeed.
3. A reservation has an expiration time, for example 10 minutes.
4. Expired reservations become available again.
5. A confirmed seat remains unavailable unless the booking is cancelled according to policy.
6. All requested seats in one booking should be reserved atomically: either all seats are reserved or none are.

## Booking Rules

1. A booking belongs to exactly one user and one event.
2. A booking must contain at least one seat.
3. All seats in a booking must belong to the venue used by that event.
4. Booking totals are calculated on the server and cannot be trusted from client input.
5. A `Pending` booking can become `Confirmed`, `Expired`, `Cancelled`, or `PaymentFailed` depending on the flow.
6. A `Confirmed` booking cannot expire automatically.
7. Repeating the same booking/payment message must not create duplicated side effects.

## Payment Rules

1. Each payment operation must have a unique idempotency identifier.
2. A booking can only become confirmed after successful payment.
3. Duplicate successful payment callbacks/messages must be handled safely.
4. Failed payment processing can be retried without charging or confirming twice.

## Cache Rules

1. Frequently read event data can be cached.
2. Cache entries must have explicit expiration times.
3. Updating an event must invalidate relevant cached event data.
4. Cached seat availability must never be treated as the final authority when confirming a reservation; the database/concurrency mechanism is authoritative.
5. Cache failure should degrade performance but should not corrupt booking correctness.

## Queue Rules

1. Messages may be delivered more than once, so consumers must be idempotent.
2. Consumers should retry transient failures.
3. Messages that repeatedly fail should be moved to a Dead-Letter Queue.
4. Booking database changes and message publication should eventually use the Outbox Pattern to avoid lost events.
5. Queue consumer failures must be observable through logs.

# Non-Functional Requirements

- Use ASP.NET Core Web API.
- Use EF Core as the ORM.
- Use a relational database such as PostgreSQL or SQL Server.
- Use Redis for distributed caching and temporary reservation-related data.
- Use RabbitMQ for asynchronous messaging.
- Support database transactions and optimistic concurrency.
- Provide validation and consistent API error responses.
- Add structured logging and health checks.
- Support automated unit and integration tests.
- Run local infrastructure through Docker Compose.

# Initial Scope

For the first implementation, focus on:

- Users
- Events
- Venues
- Seats
- Bookings
- Simulated payments
- Notifications

Advanced features such as refunds, promo codes, multi-day events, seat maps, and real payment gateway integration can be added later.