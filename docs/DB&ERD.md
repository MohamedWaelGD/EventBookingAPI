# Database Goal

Design the relational model to support event management, per-event seat reservations, bookings, payments, concurrency handling, idempotent queue consumers, and the Outbox Pattern.

# Main Entities

## User

- `Id` — primary key
- `Name`
- `Email` — unique
- `PasswordHash`
- `Role`
- `CreatedAt`

## Venue

- `Id` — primary key
- `Name`
- `Address`
- `CreatedAt`

## Seat

- `Id` — primary key
- `VenueId` — foreign key
- `Section`
- `Row`
- `Number`
- `Category`
- `CreatedAt`

Recommended unique constraint:

- `(VenueId, Section, Row, Number)`

## Event

- `Id` — primary key
- `VenueId` — foreign key
- `Name`
- `Description`
- `StartsAt`
- `BookingClosesAt`
- `Status`
- `CreatedAt`
- `UpdatedAt`

## EventSeat

Represents a physical venue seat for a specific event and stores event-specific price/state.

- `Id` — primary key
- `EventId` — foreign key
- `SeatId` — foreign key
- `Price`
- `Status`
- `RowVersion` — optimistic concurrency token

Recommended unique constraint:

- `(EventId, SeatId)`

Possible statuses:

- `Available`
- `Reserved`
- `Booked`
- `Blocked`

## Booking

- `Id` — primary key
- `UserId` — foreign key
- `EventId` — foreign key
- `Status`
- `TotalAmount`
- `ReservedUntil`
- `CreatedAt`
- `UpdatedAt`
- `RowVersion` — optional concurrency token

Possible statuses:

- `Pending`
- `Confirmed`
- `Expired`
- `Cancelled`
- `PaymentFailed`

## BookingItem

- `Id` — primary key
- `BookingId` — foreign key
- `EventSeatId` — foreign key
- `UnitPrice`

Recommended unique constraint:

- `(BookingId, EventSeatId)`

Consider an additional rule/index preventing an `EventSeat` from being attached to multiple active/confirmed bookings depending on the final reservation implementation.

## Payment

- `Id` — primary key
- `BookingId` — foreign key
- `Amount`
- `Status`
- `ProviderReference`
- `IdempotencyKey` — unique
- `CreatedAt`
- `UpdatedAt`

Possible statuses:

- `Pending`
- `Succeeded`
- `Failed`

## Notification

- `Id` — primary key
- `UserId` — foreign key
- `BookingId` — nullable foreign key
- `Type`
- `Title`
- `Message`
- `Status`
- `CreatedAt`
- `SentAt`

## OutboxMessage

- `Id` — primary key / message identifier
- `Type`
- `Payload`
- `OccurredAt`
- `ProcessedAt` — nullable
- `RetryCount`
- `Error` — nullable

## ProcessedMessage

Used by queue consumers for idempotency.

- `MessageId` — primary key
- `Consumer`
- `ProcessedAt`

A stronger alternative is a composite unique key on `(MessageId, Consumer)` if several consumers process the same published message independently.

# Relationships

- `Venue` 1 → many `Seat`
- `Venue` 1 → many `Event`
- `Event` 1 → many `EventSeat`
- `Seat` 1 → many `EventSeat`
- `User` 1 → many `Booking`
- `Event` 1 → many `Booking`
- `Booking` 1 → many `BookingItem`
- `EventSeat` 1 → many historical `BookingItem`
- `Booking` 1 → many `Payment`
- `User` 1 → many `Notification`
- `Booking` 1 → many `Notification`

# ERD

```mermaid
erDiagram
    USER ||--o{ BOOKING : creates
    USER ||--o{ NOTIFICATION : receives

    VENUE ||--o{ SEAT : contains
    VENUE ||--o{ EVENT : hosts

    EVENT ||--o{ EVENT_SEAT : offers
    SEAT ||--o{ EVENT_SEAT : maps_to

    EVENT ||--o{ BOOKING : has
    BOOKING ||--|{ BOOKING_ITEM : contains
    EVENT_SEAT ||--o{ BOOKING_ITEM : selected_as

    BOOKING ||--o{ PAYMENT : has
    BOOKING ||--o{ NOTIFICATION : triggers

    USER {
        uuid Id PK
        string Name
        string Email UK
        string PasswordHash
        string Role
        datetime CreatedAt
    }

    VENUE {
        uuid Id PK
        string Name
        string Address
        datetime CreatedAt
    }

    SEAT {
        uuid Id PK
        uuid VenueId FK
        string Section
        string Row
        string Number
        string Category
    }

    EVENT {
        uuid Id PK
        uuid VenueId FK
        string Name
        datetime StartsAt
        datetime BookingClosesAt
        string Status
    }

    EVENT_SEAT {
        uuid Id PK
        uuid EventId FK
        uuid SeatId FK
        decimal Price
        string Status
        binary RowVersion
    }

    BOOKING {
        uuid Id PK
        uuid UserId FK
        uuid EventId FK
        string Status
        decimal TotalAmount
        datetime ReservedUntil
        binary RowVersion
    }

    BOOKING_ITEM {
        uuid Id PK
        uuid BookingId FK
        uuid EventSeatId FK
        decimal UnitPrice
    }

    PAYMENT {
        uuid Id PK
        uuid BookingId FK
        decimal Amount
        string Status
        string ProviderReference
        string IdempotencyKey UK
    }

    NOTIFICATION {
        uuid Id PK
        uuid UserId FK
        uuid BookingId FK
        string Type
        string Status
    }

    OUTBOX_MESSAGE {
        uuid Id PK
        string Type
        text Payload
        datetime OccurredAt
        datetime ProcessedAt
        int RetryCount
    }

    PROCESSED_MESSAGE {
        uuid MessageId PK
        string Consumer
        datetime ProcessedAt
    }
```

# Important Indexes

- Unique index on `User.Email`.
- Index on `Event.Status` and `Event.StartsAt` for event listing/search.
- Unique index on `(EventId, SeatId)` in `EventSeat`.
- Index on `Booking.UserId` and `Booking.CreatedAt`.
- Index on `Booking.EventId` and `Booking.Status`.
- Unique index on `Payment.IdempotencyKey`.
- Index on `OutboxMessage.ProcessedAt` for retrieving pending messages.
- Unique/composite index for processed message idempotency.

# EF Core Topics To Practice With This Design

- Fluent API entity configuration
- One-to-many relationships
- Unique and composite indexes
- Migrations
- Transactions
- Optimistic concurrency with `RowVersion`
- Query projections
- `AsNoTracking`
- Pagination
- Eager vs explicit loading
- Avoiding N+1 queries
- Transactional Outbox persistence

# Design Note

`EventSeat` is important because the physical `Seat` belongs to the venue, while availability and pricing belong to a specific event. This avoids incorrectly storing `IsReserved` directly on the physical seat and allows the same venue seat to be reused across many events.