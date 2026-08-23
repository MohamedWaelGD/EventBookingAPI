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
