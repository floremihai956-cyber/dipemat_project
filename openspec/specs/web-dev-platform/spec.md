# web-dev-platform Specification

## Purpose

Defines how the Dipemat Segreteria frontend is built, checked and run locally: quality-gate scripts, same-origin routing of `/api` to the backend from configuration, and HTTPS development needed for secure cookies.

## Requirements

### Requirement: Quality-gate scripts
The frontend project SHALL provide the scripts `lint`, `typecheck`, `test`, `build` and `e2e`, and each SHALL exit non-zero when it fails. `typecheck` SHALL run with TypeScript strict mode. `lint` SHALL include the token-only color check.

#### Scenario: Clean foundation passes every gate
- **WHEN** `lint`, `typecheck`, `test` and `build` are run on the foundation
- **THEN** each exits with code 0

#### Scenario: Type error fails the gate
- **WHEN** a file contains a type error
- **THEN** `typecheck` exits non-zero

### Requirement: Same-origin API routing
The browser SHALL call the backend only through same-origin paths under `/api/`. When the backend base URL is configured, the frontend server SHALL forward `/api/*` requests to it with the path and query unchanged. The backend URL SHALL be read from server-side configuration and MUST NOT be exposed to the browser bundle.

#### Scenario: API request forwarded
- **GIVEN** the backend base URL is configured
- **WHEN** the browser requests `/api/v1/health`
- **THEN** the request is forwarded to `<backend>/api/v1/health` and the backend's response is returned to the browser

#### Scenario: Backend URL not in client bundle
- **WHEN** the production build output for the browser is searched for the configured backend URL
- **THEN** it is not found

#### Scenario: Backend URL missing
- **WHEN** the frontend starts without a backend base URL configured
- **THEN** pages still render, `/api/*` is not forwarded, and a startup warning names the missing variable

### Requirement: Environment documentation
The repository SHALL include an environment example file listing every variable the frontend reads, each with a description and a safe development value. The file MUST NOT contain secrets.

#### Scenario: Example covers configuration
- **WHEN** the environment example is compared with the variables the code reads
- **THEN** every variable read is listed in the example

### Requirement: HTTPS local development
The development server SHALL be able to serve the frontend over HTTPS on localhost with a locally trusted certificate, so that browser cookies marked `Secure` with the `__Host-` prefix are accepted.

#### Scenario: Secure origin in development
- **WHEN** the developer starts the HTTPS development script
- **THEN** the app is reachable at an `https://localhost` origin and the browser treats it as a secure context

### Requirement: No development mocks in production
Development-only tooling (request mocks, dev pages) SHALL NOT be active in a production build.

#### Scenario: Production build excludes mocks
- **WHEN** the production build is served
- **THEN** no mock service worker is registered and no mock handlers are present in the browser bundle
