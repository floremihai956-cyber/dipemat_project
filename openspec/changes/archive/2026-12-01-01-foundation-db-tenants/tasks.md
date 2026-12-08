# Tasks

## 1. Prerequisites and solution scaffold

- [x] 1.1 Check that a .NET 10 SDK is installed and the Docker engine is running. If either is missing, stop and ask the user (do not target an older framework). Verify that `dotnet --list-sdks` shows 10.x and `docker info` succeeds.
- [x] 1.2 Check the current stable versions, licenses and registration APIs of EF Core, the Npgsql provider, Mediator, FluentValidation, ASP.NET Core OpenAPI, xUnit and Testcontainers in their official docs. Verify that versions and licenses are listed in `backend/README.md`, that any non-permissive license is reported to the user, and that design.md is corrected where an API differs.
- [x] 1.3 Create `backend/` with `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore`, `Dipemat.slnx` and the six projects with the references in design.md D1. Verify that `dotnet build` reports 0 warnings and 0 errors, and that a temporary unused variable makes it fail.
- [x] 1.4 Write the architecture tests for Domain and Core, checking both assembly references and `.csproj` entries (design.md D13). Verify that `dotnet test` passes, and that temporarily adding a Core → Infrastructure reference, or a framework reference in Domain, fails with the reference named.

## 2. Local services and configuration

- [x] 2.1 Add `docker-compose.yml` (pgvector PostgreSQL and Mailpit, pinned tags, `127.0.0.1` ports, named volume) and `.env.example` without values for secrets. Verify that `docker compose up -d` becomes healthy, `select * from pg_available_extensions where name = 'vector'` returns a row, `http://localhost:8025` answers, a test row survives `docker compose down` followed by `up`, and `.env` is ignored.
- [x] 2.2 Add `IModule`, `AddInfrastructure` with the explicit module list, and validated `DatabaseOptions` (design.md D6). Verify with tests that a missing and a malformed connection string both fail startup, naming the key and not printing the value.
- [x] 2.3 Set up the Api and Worker hosts with scoped Mediator, validator registration, `ValidationBehavior`, `ValidateScopes` and `ValidateOnBuild` in all environments, and the shared user-secrets ID. Put the Api on `http://localhost:5080`. Verify with tests that each host's container builds, that adding an unresolvable service or a scoped-into-singleton dependency fails startup, and that the behavior stops an invalid probe message before its handler.
- [x] 2.4 Document the prerequisites, services and secrets in `backend/README.md`. Verify that the commands run as written.

## 3. API platform

- [x] 3.1 Add the correlation middleware and JSON logging with the category levels in design.md D4. Verify with tests: a generated ID, a reused valid ID, a replaced unsafe ID, and a captured log that contains the request entry but none of the markers sent in the body, query string, `Cookie` and `Authorization`.
- [x] 3.2 Add the problem-details customizer, exception handler, status-code handling and error code constants (design.md D3). Verify with tests, using the test-only probe endpoint, in both Development and Production: two invalid fields with camelCase `errors`, malformed JSON → 400 `validation_error`, unknown route → 404 `not_found`, 405 and 415 → `invalid_request`, and a thrown marker → 500 `internal_error` without the marker or a stack trace but logged with the same `correlationId`.
- [x] 3.3 Add the health endpoints (design.md D5). Verify with tests against a real database and an unreachable one: live is 200 in both; ready and `/api/v1/health` return 200 and 503 with identical bodies, within 10 seconds, and without host, user or exception text.
- [x] 3.4 Add OpenAPI (Development only), export `backend/openapi/v1.json` and add the drift test with `UPDATE_OPENAPI=1` (design.md D12). Verify that the document lists `/api/v1/health`, that it is 404 in Production, and that editing the exported file fails the test with the regeneration instruction.

## 4. Tenant persistence

- [x] 4.1 Add `Tenant` and `TenantStatus` in Domain, with secure tenant-key generation. Verify with unit tests that keys are 43 base64url characters and unique over a large sample, and that the architecture tests still pass.
- [x] 4.2 Add `AppDbContext`, `TenantConfiguration` as in design.md D8, the persistence module, the database health check wiring and the Testcontainers fixture. Create the initial migration. Verify on real PostgreSQL that it applies to an empty database and that no model change is pending.
- [x] 4.3 Add integration tests for the constraints: duplicate code and duplicate key rejected, a bad code format rejected, `Status` readable as text, a direct SQL update to `Expired` rejected, a UTC time round trip, a stale second save raising a concurrency error without overwriting, and `TN-11` accepted. Verify that they pass.

## 5. Migrate and seed commands

- [x] 5.1 Add the `db migrate` command to the Api (design.md D10). Verify with tests: success on an empty database, a second run changes nothing, a non-zero exit when the database is unreachable, and no web server started.
- [x] 5.2 Add the seeder and the `db seed` command (design.md D11). Verify with integration tests: exactly `TN-01`…`TN-10`; `Available` in Development and `Draft` in Production and Staging; a second run keeps a changed name, status and key; a Development re-seed leaves `Draft`; a deleted code is restored alone; `TN-11` is untouched; two parallel runs both succeed with ten rows; keys differ across two databases; the output and logs contain no key; and an unmigrated database gives a non-zero exit.
- [x] 5.3 Add the migrate and seed commands to `backend/README.md`, including how the environment is chosen, plus the run, test and OpenAPI regeneration commands. Verify that every documented command runs as written on a fresh database volume.

## 6. Integration checks

- [x] 6.1 Start the Api and the Worker with the database stopped, then against an empty database. Verify that both stay running, that readiness is 503 and then 200, and that no table was created.
- [x] 6.2 With the frontend `BACKEND_URL=http://localhost:5080`, if `01-fe-foundation-ui-theme` task 6.1 is done, verify that `/api/v1/health` is proxied ("Avvio e health" joint check). Otherwise call the Api directly and report the joint check as not verified.
- [x] 6.3 Run `dotnet build`, `dotnet test` and `dotnet list package --vulnerable --include-transitive`, and search the committed files for real secrets. Report the commands, real results, test counts, anything not verified and the decisions to confirm.
