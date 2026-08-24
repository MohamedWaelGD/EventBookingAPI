# API Endpoints

## Health

### Liveness Check

**Method**: GET
**Path**: /healthz

**Description**: Returns 200 when the API process is alive and ready to accept
requests. Used by container orchestrators and load balancers to determine
whether traffic should be routed to this replica.

**Results**:
- 200 OK: API is healthy

## Identity

### Register

**Method**: POST
**Path**: /api/identity/register

**Description**: Creates a new user account. The email is normalized to
lowercase and must be unique. The password is hashed with BCrypt before
persisting. Returns a signed JWT so the caller is immediately authenticated.

**Results**:
- 201 Created: User created, returns AuthResponse with token
- 400 Bad Request: Validation failed. Returns a problem response with field errors in an `errors` object, for example `{"Name":["'Name' must not be empty."]}`
- 409 Conflict: Email already exists

### Login

**Method**: POST
**Path**: /api/identity/login

**Description**: Authenticates a user by email and password. Returns a signed
JWT token on success.

**Results**:
- 200 OK: Returns AuthResponse with token
- 400 Bad Request: Validation failed. Returns a problem response with field errors in an `errors` object
- 401 Unauthorized: Invalid email or password

### Get Profile

**Method**: GET
**Path**: /api/identity/profile

**Description**: Returns the profile of the currently authenticated user.
Requires a valid JWT in the Authorization header.

**Results**:
- 200 OK: Returns UserProfileResponse
- 401 Unauthorized: Missing or invalid token

### Update Profile

**Method**: PUT
**Path**: /api/identity/profile

**Description**: Updates the name of the currently authenticated user.
Requires a valid JWT in the Authorization header.

**Results**:
- 200 OK: Returns updated UserProfileResponse
- 400 Bad Request: Validation failed. Returns a problem response with field errors in an `errors` object
- 401 Unauthorized: Missing or invalid token

## Venues

### Create Venue

**Method**: POST
**Path**: /api/venues

**Description**: Creates a new venue with a name and address. Admin only.

**Results**:
- 201 Created: Venue created successfully
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin

### List Venues

**Method**: GET
**Path**: /api/venues

**Description**: Returns a paginated list of venues. Supports search by name or address.

**Query Parameters**:
- `search` (optional): Text to search in venue name and address
- `page` (optional): Page number, default 1
- `pageSize` (optional): Page size, default 20

**Results**:
- 200 OK: Returns paginated venues with items, totalCount, page, pageSize, totalPages
- 401 Unauthorized: Missing or invalid token

### Get Venue

**Method**: GET
**Path**: /api/venues/{venueId}

**Description**: Returns venue details including seat count.

**Results**:
- 200 OK: Returns venue detail
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Venue not found

### Update Venue

**Method**: PUT
**Path**: /api/venues/{venueId}

**Description**: Updates venue name and address. Admin only.

**Results**:
- 200 OK: Venue updated successfully
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Venue not found

### List Venue Seats

**Method**: GET
**Path**: /api/venues/{venueId}/seats

**Description**: Returns a paginated list of seats for a venue. Supports filtering by section and category.

**Query Parameters**:
- `section` (optional): Filter by section name (contains match)
- `category` (optional): Filter by category (contains match)
- `page` (optional): Page number, default 1
- `pageSize` (optional): Page size, default 100

**Results**:
- 200 OK: Returns paginated seats with items, totalCount, page, pageSize, totalPages
- 401 Unauthorized: Missing or invalid token

### Add Seats

**Method**: POST
**Path**: /api/venues/{venueId}/seats

**Description**: Bulk-add seats to a venue. Each seat must have a unique (Section, Row, Number) combination. Admin only.

**Results**:
- 200 OK: Seats added successfully
- 400 Bad Request: Validation failed or duplicate seat locations
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Venue not found

### Update Seat

**Method**: PUT
**Path**: /api/venues/{venueId}/seats/{seatId}

**Description**: Updates seat details. Admin only.

**Results**:
- 200 OK: Seat updated successfully
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Seat not found

### Delete Seat

**Method**: DELETE
**Path**: /api/venues/{venueId}/seats/{seatId}

**Description**: Deletes a seat from a venue. Admin only.

**Results**:
- 204 No Content: Seat deleted successfully
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Seat not found

## Events

### Search Published Events

**Method**: GET
**Path**: /api/events

**Description**: Returns published events with optional search, filtering, and sorting. Public endpoint.

**Query Parameters**:
- `search` (optional): Text to search in event name and description
- `venueId` (optional): Filter by venue ID
- `startsFrom` (optional): Filter events starting from this date
- `startsTo` (optional): Filter events starting up to this date
- `sortBy` (optional): Sort field, either `startsAt` (default) or `name`
- `sortOrder` (optional): `asc` (default) or `desc`
- `page` (optional): Page number, default 1
- `pageSize` (optional): Page size, default 20

**Results**:
- 200 OK: Returns paginated event search results

### Get Published Event Detail

**Method**: GET
**Path**: /api/events/{eventId}

**Description**: Returns published event details. Public endpoint.

**Results**:
- 200 OK: Returns event detail
- 404 Not Found: Event not found or not published

### Create Event

**Method**: POST
**Path**: /api/events

**Description**: Creates a new event in draft status. The venue must exist. Admin only.

**Results**:
- 201 Created: Event created as draft
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Venue not found

### Get Event Admin Detail

**Method**: GET
**Path**: /api/events/admin/{eventId}

**Description**: Returns full event details including timestamps. Admin only.

**Results**:
- 200 OK: Returns full event detail
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event not found

### Update Event

**Method**: PUT
**Path**: /api/events/{eventId}

**Description**: Updates event details. Only draft events can be updated. Admin only.

**Results**:
- 200 OK: Event updated successfully
- 400 Bad Request: Validation failed or event is not a draft
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event not found

### Publish Event

**Method**: POST
**Path**: /api/events/{eventId}/publish

**Description**: Publishes a draft event. The event must have a future start time, a booking close time before the start, and configured seats. Admin only.

**Results**:
- 200 OK: Event published successfully
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event not found
- 409 Conflict: Event cannot be published (wrong status, invalid dates, or no seats)

### Cancel Event

**Method**: POST
**Path**: /api/events/{eventId}/cancel

**Description**: Cancels an event. A completed event cannot be cancelled. Admin only.

**Results**:
- 200 OK: Event cancelled successfully
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event not found
- 409 Conflict: Event cannot be cancelled (already completed)

### Delete Event

**Method**: DELETE
**Path**: /api/events/{eventId}

**Description**: Deletes a draft event. The event must have no existing bookings. Admin only.

**Results**:
- 204 No Content: Event deleted successfully
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event not found
- 409 Conflict: Event is not a draft or has bookings

## Booking Inventory

### Provision Inventory

**Method**: PUT
**Path**: /api/events/{eventId}/inventory

**Description**: Creates EventSeat records for every seat in the venue. All venue seats must be included with a positive price. Can only be run on draft events. Admin only.

**Results**:
- 200 OK: Inventory provisioned successfully
- 400 Bad Request: Validation failed, seat IDs don't belong to venue, or event already has inventory
- 401 Unauthorized: Missing or invalid token
- 403 Forbidden: User is not an admin
- 404 Not Found: Event or venue not found
- 409 Conflict: Event is not a draft

## Booking Seats

### Get Available Seats

**Method**: GET
**Path**: /api/events/{eventId}/seats/availability

**Description**: Returns all seats for an event with their availability status.
Only seats with status `Available` are returned. Seats held by pending
reservations are excluded until they expire and are released by the background
worker. Public endpoint.

**Results**:
- 200 OK: Returns availability summary with totalSeats, availableSeats, and seat list

## Bookings

### Create Booking

**Method**: POST
**Path**: /api/bookings

**Description**: Reserves one or more available seats for a published event.
All requested seats must be unique, belong to the specified event, and be
currently available. After the database reservation is committed, an advisory
Redis hold is acquired for each seat using `SET NX` to reduce contention.
If Redis is unavailable the operation still succeeds since the database is
authoritative. A background expiration worker releases seats whose
`ReservedUntil` timestamp has passed. An outbox message is persisted in the
same transaction. The booking starts in `Pending` status with a configurable
reservation window (default 10 minutes).

**Results**:
- 201 Created: Booking created with reserved seats, booking detail, and reservation expiry
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Event or seat not found
- 409 Conflict: Event not bookable, booking deadline passed, event started, or one or more seats unavailable. Conflict response includes `unavailableSeatIds` extension.

### Get My Bookings

**Method**: GET
**Path**: /api/bookings

**Description**: Returns a paginated list of bookings owned by the currently
authenticated user, ordered by creation date descending.

**Query Parameters**:
- `page` (optional): Page number, default 1
- `pageSize` (optional): Page size, default 20

**Results**:
- 200 OK: Returns paginated bookings list
- 401 Unauthorized: Missing or invalid token

### Get Booking

**Method**: GET
**Path**: /api/bookings/{bookingId}

**Description**: Returns the full detail of a specific booking, including all
booking items. Only the booking owner can access this endpoint.

**Results**:
- 200 OK: Returns booking detail with items
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Booking not found or not owned by the user

### Cancel Booking

**Method**: POST
**Path**: /api/bookings/{bookingId}/cancel

**Description**: Cancels a pending booking that has not yet expired, releasing
all held seats back to available and releasing the corresponding Redis
advisory holds. If the booking's reservation window has already elapsed, the
booking is expired instead of cancelled. Only the booking owner may cancel.

**Results**:
- 200 OK: Booking cancelled (or expired), seats released
- 400 Bad Request: Validation failed
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Booking not found or not owned by the user
- 409 Conflict: Booking cannot be cancelled from its current status

## Payments

### Create Payment

**Method**: POST
**Path**: /api/payments

**Description**: Processes a payment attempt for a pending booking. The request
must include a client-generated idempotency key (either `IdempotencyKey` in
the request body or `Idempotency-Key` header) and a deterministic mock
`Outcome` (`Succeed` or `Fail`). The booking must be owned by the
authenticated user, currently in `Pending` status, and within its reservation
window.

The server atomically claims the booking for payment processing before
invoking the mock provider. This prevents duplicate successful payments from
concurrent requests using different idempotency keys for the same booking.

Replaying the same idempotency key returns the original result without
calling the payment provider again, and the replay is verified against the
authenticated user's ownership. A failed payment attempt does not release
seats; the user can retry with a new idempotency key until the reservation
expires. A successful payment confirms the booking and marks reserved seats
as `Booked`.

The server always uses the stored booking total; the client cannot supply an
arbitrary amount. The mock provider is non-sensitive and must not be used for
real payment data.

**Results**:
- 201 Created: New payment attempt processed, returns payment result
- 200 OK: Idempotent replay, returns the original payment result
- 400 Bad Request: Validation failed (missing fields, invalid outcome, missing idempotency key)
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Booking not found or not owned by the user
- 409 Conflict: Booking is not payable (already confirmed, cancelled, expired, in payment processing, or reservation elapsed)

## Notifications

### List My Notifications

**Method**: GET
**Path**: /api/notifications

**Description**: Returns paginated notifications for the authenticated user,
ordered by creation date descending. The response includes an unread count.
Only the caller's own notifications are returned.

**Results**:
- 200 OK: Returns paginated notifications with unread count
- 400 Bad Request: Validation failed (page < 1, pageSize outside 1-100)
- 401 Unauthorized: Missing or invalid token

### Mark Notification As Read

**Method**: PUT
**Path**: /api/notifications/{id}/read

**Description**: Marks a specific notification as read for the authenticated
user. Idempotent: marking an already-read notification returns the same result
without error. Rejects access to notifications belonging to other users.

**Results**:
- 200 OK: Notification marked as read
- 400 Bad Request: Validation failed (empty userId or notificationId)
- 401 Unauthorized: Missing or invalid token
- 404 Not Found: Notification not found or does not belong to the user
