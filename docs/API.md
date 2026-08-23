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
