# backend-dev-platform Specification

## Purpose

Defines how the Dipemat Segreteria backend is built, configured and run: quality gates, layer boundaries, local services, secrets, and the checks applied when the Api and the Worker start.

## Requirements

### Requirement: Build and test gates
The backend SHALL build with zero warnings, with warnings treated as errors and nullable reference checks enabled in every project. All automated tests SHALL pass with one test command. Tests that depend on the database MUST run against a real PostgreSQL server, not an in-memory substitute.

#### Scenario: Clean checkout
- **WHEN** the documented build and test commands run on a clean checkout with the prerequisites installed
- **THEN** the build reports no warnings and every test passes

#### Scenario: Warning introduced
- **WHEN** code that raises a compiler warning is added
- **THEN** the build fails

### Requirement: Layer dependency rules
The domain layer SHALL depend on no other project, package or web framework. The application core SHALL depend on no other project than the domain, and MUST NOT depend on infrastructure, a database provider or the web framework. Automated tests SHALL enforce both rules.

#### Scenario: Forbidden reference
- **WHEN** a forbidden project, package or framework reference is added to the domain or the core
- **THEN** the architecture tests fail and name the reference

### Requirement: Local development services
The repository SHALL provide a container definition that starts a PostgreSQL server with the pgvector extension available, and a Mailpit mail catcher. Their ports SHALL be reachable only from the local machine, and database data SHALL survive a restart of the containers.

#### Scenario: Start services
- **WHEN** a developer follows the README to start the services
- **THEN** PostgreSQL accepts connections, the pgvector extension is listed as available, and the Mailpit web page opens

#### Scenario: Data survives restart
- **WHEN** the containers are stopped and started again
- **THEN** the data written before is still present

### Requirement: No secrets in the repository
Committed files MUST NOT contain real passwords, keys or connection strings. Secrets SHALL come from user secrets or environment variables. An example environment file SHALL list every variable a developer must set, without real values.

#### Scenario: Example file is complete
- **WHEN** a developer sets only the variables in the example file and the documented user secrets
- **THEN** the local services, the database commands, the Api and the Worker all run

### Requirement: Validated configuration
The Api and the Worker SHALL validate required configuration at startup. If a required value is missing or invalid, the process MUST stop with a non-zero exit code and an error that names the setting without printing its value.

#### Scenario: Missing database setting
- **WHEN** the Api or the Worker starts without a database connection setting
- **THEN** it exits with a non-zero code and the error names that setting

### Requirement: Validated service wiring
In every environment, the Api and the Worker SHALL check at startup that all registered services can be constructed and that no longer-lived service captures a shorter-lived one. A violation MUST stop startup.

#### Scenario: Unresolvable service
- **WHEN** a registered service needs a dependency that is not registered
- **THEN** startup fails before any request or background job is processed

### Requirement: Api and Worker startup
With valid configuration, the Api and the Worker SHALL start and stay running even when the database is unreachable. Neither of them SHALL change the database schema or seed data at startup. In local development the Api SHALL listen on `http://localhost:5080`.

#### Scenario: Start without database
- **WHEN** the Api and the Worker start while the database is stopped
- **THEN** both keep running, and Api readiness reports 503

#### Scenario: Start on an empty database
- **WHEN** the Api and the Worker start against an empty database
- **THEN** the database is still empty afterwards

### Requirement: Developer documentation
A backend README SHALL list the prerequisites and the commands to start the services, set the secrets, create and seed the database, run the Api and the Worker, run the tests and regenerate the exported API description.

#### Scenario: Follow the README
- **WHEN** a developer runs the documented commands in order on a machine with the prerequisites
- **THEN** every command succeeds as written
