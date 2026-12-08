# Proposal

## Why

There is no backend yet, and every later backend change (identity and RLS, plans, signup checkout, registration, login) needs a shared solution, a real PostgreSQL database and the pool of tenants that studios are assigned to. This change builds that base once: backend module 1.0 plus the database and tenant part of module 1.1. It also lets the frontend run its "Avvio e health" joint check.

## What Changes

- New .NET 10 solution in `backend/` with the projects `Dipemat.Api`, `Dipemat.Worker`, `Dipemat.Core`, `Dipemat.Domain`, `Dipemat.Infrastructure` and `Dipemat.Tests`. Warnings are errors, nullable is enabled, package versions are pinned centrally, and dependency rules are enforced by tests.
- Development environment: Docker Compose with PostgreSQL (pgvector image) and Mailpit, `.env.example` without real values, secrets through user-secrets or environment variables, and a README with the start commands. The Api listens on `http://localhost:5080` in development, the address the frontend proxy uses.
- Composition: `IModule` with an explicit module list, Mediator (martinothamar) with Scoped lifetime, a FluentValidation pipeline behavior, typed configuration validated at startup, and DI scope and build validation in Api and Worker.
- API conventions: all errors are `application/problem+json` with a `code` field. Validation failures return 400 `validation_error` with errors per field. Unexpected failures return 500 without internal details. Each request has a correlation ID, and logs are structured and contain no bodies or query strings.
- Health: `GET /health/live`, `GET /health/ready` (checks the database), and `GET /api/v1/health`, which gives the same result as readiness and is reachable through the frontend `/api` proxy.
- OpenAPI document served in Development only, and exported to a versioned file for the frontend.
- Database: EF Core Code First on PostgreSQL, one configuration class per entity, and an initial migration.
- `Tenant` entity as in ANALISI.md §4: unique `Code` and random unique `TenantKey`, status stored as text, `xmin` concurrency token.
- Idempotent seeder for `TN-01` … `TN-10`: status `Draft`, or `Available` only in Development. It never overwrites existing rows.
- Explicit commands to migrate and seed the database. Api and Worker never do either at startup.
- Naming: the product is "Dipemat Segreteria" and the backend uses the `Dipemat.*` prefix (confirmed on 2026-12-01).
- **Out of scope** (each belongs to a later change):
  - ASP.NET Identity, users, roles, the `Tenant.OwnerUserId` relationship, RLS, separate database roles, EF tenant query filters, audit log and the SuperAdmin command (`02-identity-rls-audit`)
  - Subscription plans, including the Development-only sample plans (`03-subscription-plans`). Plans differ only in duration and price (ANALISI.md §6.6), so a tenant carries no user limit and no expiry of its own: expiry comes from its subscription
  - Subscription renewal and the expiry warning to the owner (changes `10`)
  - CSRF, checkout, reservation and other tenant state transitions, outbox, Hangfire and email (`04` onwards)
  - Authentication of any kind

## Capabilities

### New Capabilities
- `api-platform`: behavior every API endpoint shares, namely the error format, correlation IDs, safe logging, health endpoints and OpenAPI exposure.
- `backend-dev-platform`: how the backend is built, configured and run locally, namely quality gates, layer dependency rules, validated configuration, local services and startup behavior.
- `tenant-registry`: the pool of studio tenants, namely tenant identity and data rules, database creation through migrations, and idempotent seeding.

### Modified Capabilities
- None. `openspec/specs/` is empty.

## Impact

- **New code**: `backend/` (whole solution), including `backend/openapi/` for the exported API document.
- **API**: only the three health endpoints. Two additions to the ANALISI.md §9 error contract, which defines no codes for these cases: `internal_error` (500) and `invalid_request` (other 4xx raised by the framework, such as 405 and 415). `/api/v1/health` is also an addition.
- **Frontend**: `BACKEND_URL=http://localhost:5080` matches `01-fe-foundation-ui-theme`, which left the port open. The `correlationId` in error responses is what the error page can show as its support reference code.
- **Documentation**: ANALISI.md §9 and `PROMPT_BACKEND_NET.md` do not yet list the additions above.
- **Dependencies**: EF Core, Npgsql EF Core provider, Mediator, FluentValidation, ASP.NET Core OpenAPI, xUnit and Testcontainers for PostgreSQL. Stable versions and licenses are checked at install time.
- **Local prerequisites**: the .NET 10 SDK (this machine currently has only 9.0.x) and a running Docker engine (installed, but not running when this was written).
