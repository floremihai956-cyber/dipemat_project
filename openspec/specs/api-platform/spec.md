# api-platform Specification

## Purpose

Defines the behavior every Dipemat Segreteria API endpoint shares: the error format, request correlation, safe logging, health reporting and the published API description.

## Requirements

### Requirement: Uniform error format
Every API error response SHALL use `application/problem+json` and SHALL include a string `code` and the request's `correlationId`. Health endpoint responses are the only exception.

#### Scenario: Unknown route
- **WHEN** a client requests a path that no endpoint serves
- **THEN** the response is 404 problem details with `code` = `not_found`

#### Scenario: Other client error raised by the platform
- **WHEN** the platform rejects a request with a 4xx status other than 400 or 404, such as 405 or 415
- **THEN** the response keeps that status and is problem details with `code` = `invalid_request`

### Requirement: Validation errors
A request that fails input validation SHALL return 400 with `code` = `validation_error` and an `errors` object that maps each invalid field, named in camelCase as in the request JSON, to a list of messages. A request that fails validation MUST NOT reach its operation.

#### Scenario: Invalid fields
- **WHEN** a request has two invalid fields
- **THEN** the response is 400 `validation_error`, `errors` has one entry for each of the two fields, and the operation is not executed

#### Scenario: Malformed body
- **WHEN** a request body is not valid JSON
- **THEN** the response is 400 problem details with `code` = `validation_error`

### Requirement: Unexpected errors hide internals
An unhandled failure SHALL return 500 with `code` = `internal_error`. In every environment the response MUST NOT contain exception messages, exception types, stack traces, SQL or configuration values. The failure SHALL be logged on the server with the same correlation ID.

#### Scenario: Unhandled exception
- **WHEN** an operation throws an unexpected exception whose message contains a marker string
- **THEN** the response is 500 `internal_error` without the marker or a stack trace, and the server log has an error entry with the response's `correlationId`

### Requirement: Request correlation
Every request SHALL have a correlation ID, returned in the `X-Correlation-ID` response header and attached to every log entry written while handling it. A client-supplied `X-Correlation-ID` SHALL be reused only if it is 8–64 letters, digits or hyphens; otherwise the server MUST generate a new one.

#### Scenario: Generated ID
- **WHEN** a request arrives without `X-Correlation-ID`
- **THEN** the response header holds a new ID, and two such requests get different IDs

#### Scenario: Valid client ID
- **WHEN** a request arrives with a well-formed `X-Correlation-ID`
- **THEN** the response header holds the same value

#### Scenario: Unsafe client ID
- **WHEN** the supplied value is too long or contains other characters
- **THEN** the server ignores it and returns a generated ID

### Requirement: Safe structured logging
The Api and the Worker SHALL write structured logs. A request log entry SHALL record the method, the path, the status code, the duration and the correlation ID. Logs MUST NOT contain request or response bodies, query strings, cookies, authorization headers, connection strings or passwords.

#### Scenario: Sensitive request data
- **WHEN** a request carries marker strings in its body, query string, `Cookie` header and `Authorization` header
- **THEN** none of the markers appears in the logs, and one request entry with the method, path, status, duration and correlation ID does

### Requirement: Liveness endpoint
`GET /health/live` SHALL return 200 whenever the Api process can handle requests, without checking any external dependency.

#### Scenario: Database down
- **WHEN** the database is unreachable and a client calls `GET /health/live`
- **THEN** the response is 200

### Requirement: Readiness endpoint
`GET /health/ready` SHALL return 200 when the Api can connect to the database and 503 when it cannot, answering within 10 seconds in both cases. The body SHALL report only the overall status, with no connection or error details.

#### Scenario: Database available
- **WHEN** the database accepts connections
- **THEN** `GET /health/ready` returns 200

#### Scenario: Database unavailable
- **WHEN** the database is unreachable
- **THEN** `GET /health/ready` returns 503 within 10 seconds, and the body has no host name, user name or exception text

### Requirement: Health through the API base path
`GET /api/v1/health` SHALL return the same status code and body as `GET /health/ready`, without authentication, so that a client limited to `/api/*` can check the backend.

#### Scenario: Same result as readiness
- **WHEN** a client calls `GET /api/v1/health` with the database available and then unavailable
- **THEN** it receives 200 and then 503, with the same bodies as the readiness endpoint

### Requirement: API description
In the Development environment the Api SHALL serve an OpenAPI document that describes its `/api/v1` endpoints. In every other environment the document MUST NOT be served.

#### Scenario: Development
- **WHEN** the document is requested in Development
- **THEN** it is returned and lists `GET /api/v1/health`

#### Scenario: Production
- **WHEN** the document is requested in Production
- **THEN** the response is 404

### Requirement: Exported API description
The repository SHALL contain an exported copy of the OpenAPI document for the frontend. The automated tests MUST fail when that copy differs from what the Api currently describes.

#### Scenario: Stale export
- **WHEN** an `/api/v1` endpoint changes and the exported copy is not updated
- **THEN** the test run fails and states how to regenerate the file
