# Design

## Context

There is no backend yet. The repository holds the documents, `brand/`, `openspec/` and the `frontend/` project that is being built by `01-fe-foundation-ui-theme`. It is not under git. ANALISI.md is the source of truth (§3 structure, §4 tenant, §7 security, §9 API), and `PROMPT_BACKEND_NET.md` fixes the stack.

State of this machine on 2026-12-01: the .NET 10 SDK and a running Docker engine (29.1.5, Compose 5.0.1) were installed by the user before work started. Package versions and library APIs were checked at install time; where they differed from the first draft of this design, the decisions below were corrected (marked "checked"). See proposal.md for motivation and the specs for requirements.

## Goals / Non-Goals

**Goals:**
- A solution layout and composition conventions that later changes extend without restructuring.
- Architecture, error-format and secrecy rules enforced by tests, not by review alone.
- A database setup that `02-identity-rls-audit` can add Identity, roles and RLS to without rewriting it.

**Non-Goals:**
- No business endpoints, authentication, CSRF or rate limiting.
- No Hangfire, outbox or MailKit. They arrive with the first background job. Mailpit is only started.
- No repository abstraction over EF Core and no tenant state-transition rules (they belong to the signup changes).
- No production deployment: no application container images, CI or reverse proxy.

## Decisions

### D1 — Solution layout
```
backend/
  Dipemat.slnx, global.json (.NET 10 SDK), Directory.Build.props,
  Directory.Packages.props, .editorconfig, .gitignore, .env.example,
  docker-compose.yml, README.md, openapi/v1.json
  Dipemat.Api/            Program.cs, Endpoints/, Errors/, Correlation/, Health/, Cli/
  Dipemat.Worker/         Program.cs
  Dipemat.Core/           Behaviors/, Features/<Area>/<UseCase>/, Abstractions/
  Dipemat.Domain/         Tenants/Tenant.cs, TenantStatus.cs
  Dipemat.Infrastructure/ Modules/, Persistence/ (DbContext, Configurations/, Migrations/, Seeding/)
  Dipemat.Tests/          Architecture/, Api/, Persistence/, Fixtures/
```
References: Domain → nothing; Core → Domain; Infrastructure → Core and Domain; Api and Worker → Core and Infrastructure. `Directory.Build.props` sets `Nullable` and `TreatWarningsAsErrors`. Central package management pins every version. Generated migration files are marked as generated code in `.editorconfig`, instead of lowering the warning rules globally.

*Alternative:* one test project per layer. Rejected: ANALISI §3 defines a single `Tests` project.

### D2 — Composition
`IModule` has one method that registers services from `IServiceCollection` and `IConfiguration`. `AddInfrastructure` instantiates an explicit, ordered array of modules, with no assembly scanning. This change ships only the persistence module.

Mediator is registered in the Api and Worker projects, because its source generator emits code into the project that references it: `Mediator.Abstractions` in Core, `Mediator.SourceGenerator` in the two hosts, `ServiceLifetime.Scoped`, scanning the Core assembly. `ValidationBehavior<TMessage,TResponse>` runs all `IValidator<TMessage>` instances and throws FluentValidation's `ValidationException`. Validators are registered from Core. *Checked:* the behavior is registered as a scoped open generic `IPipelineBehavior<,>`, which Mediator resolves for every message; `MediatorOptions.PipelineBehaviors` is not used.

Both hosts set `ValidateScopes` and `ValidateOnBuild` in every environment, not only in Development, which is the default.

### D3 — Errors
`AddProblemDetails` with one customizer adds `code` and `correlationId` to every problem response. Three paths feed it:
- an `IExceptionHandler`: `ValidationException` → 400 `validation_error` with camelCase `errors`; `BadHttpRequestException` → its status; anything else → 500 `internal_error`;
- status-code pages, for empty 404, 405 and 415 responses;
- `ThrowOnBadRequest` set the same way in all environments, so that a malformed body behaves identically everywhere.

The exception handler is registered explicitly in every environment, so the developer exception page never shapes a response. Codes are constants in one class, taken from ANALISI §9 plus `internal_error` and `invalid_request`.

Validation has no endpoint to exercise it yet. The test project defines a probe message, validator and endpoints, and adds them through an `IStartupFilter` in `WebApplicationFactory`. *Checked:* Mediator generates its handlers at build time, so a test-only message cannot be dispatched through it. The probe endpoint instead runs the message through the pipeline behaviors resolved from the application's own container, which proves what is registered. No probe route ships in the application.

*Alternative:* a Development-only probe endpoint. Rejected: it is product surface that exists only for tests.

### D4 — Correlation and logging
A first-in-pipeline middleware validates or creates `X-Correlation-ID` (regex `^[A-Za-z0-9-]{8,64}$`), writes the response header and opens a logging scope. It then writes the one request log entry (method, path without query, status, duration).

Logging uses the built-in JSON console formatter with scopes included. **The `Microsoft.AspNetCore` categories are set to `Warning`**, because the default Information-level hosting log prints the full URL with its query string. HTTP body logging is not enabled, EF sensitive-data logging stays off, and Npgsql's "include error detail" stays off.

*Alternative:* Serilog. Rejected for now: the built-in logger meets the requirement without another dependency.

### D5 — Health
Two `MapHealthChecks` routes: `/health/live` runs no checks, and `/health/ready` runs the checks tagged `ready`. `/api/v1/health` maps the same predicate and response writer as readiness, so the two cannot diverge. The writer returns `{"status":"Healthy"}` or `{"status":"Unhealthy"}`. The database check only opens a connection and runs a trivial query, with a timeout of about 5 seconds. It does not check for pending migrations.

`/api/v1/health` must appear in the OpenAPI document. If `MapHealthChecks` routes are not described, it is implemented as a thin endpoint over `HealthCheckService` that uses the same predicate and writer.

The Worker has no HTTP surface and no health endpoint.

### D6 — Configuration and secrets
A `DatabaseOptions` section (`Database:ConnectionString`, environment variable `Database__ConnectionString`) is bound with data annotations, a custom check that the string parses, and `ValidateOnStart`. Validation messages name the key only, and the parser's exception is not forwarded, because it can echo parts of the value.

Local secrets: `.env` (gitignored) feeds Compose with the PostgreSQL password, which has no committed default; the applications read user secrets. .NET does not load `.env` files, so the README shows the `dotnet user-secrets set` commands for both hosts, which share one secrets ID.

The Api's HTTP launch profile uses `http://localhost:5080`, matching the frontend's `BACKEND_URL`.

### D7 — Local services
Compose runs a `pgvector/pgvector` PostgreSQL image and `axllent/mailpit`, with pinned tags chosen at install time. Ports are bound to `127.0.0.1` only (PostgreSQL 5432, SMTP 1025, Mailpit UI 8025), and the host ports can be overridden through `.env`. A named volume holds the data. Its mount path is checked against the chosen image's documentation, because it differs between PostgreSQL major versions.

The extension only has to be available. It is not created until the RAG phase.

### D8 — Persistence model
`AppDbContext` has one `IEntityTypeConfiguration` per entity, and table and column names follow ANALISI (`Tenants`, PascalCase).

`Tenants`:

| Column | Type and rules |
|---|---|
| `Id` | `uuid`, primary key, generated by the application |
| `Code` | `varchar(10)`, required, unique, check `^TN-[0-9]{2,}$` |
| `TenantKey` | `varchar(64)`, required, unique |
| `Name` | `varchar(150)`, nullable |
| `Status` | `varchar(20)`, required, enum stored as text, check constraint listing the seven values |
| `OwnerUserId` | `uuid`, nullable, **no foreign key yet** |
| `ReservedUntil`, `AssignedAt`, `ActivatedAt` | `timestamptz`, nullable, `DateTimeOffset` in UTC |
| `Version` | mapped to the `xmin` system column as the concurrency token |

`TenantKey` is 32 bytes from `RandomNumberGenerator`, base64url encoded (43 characters). `Tenant` lives in Domain with no EF or other package dependency. Time comes from `TimeProvider`. *Checked:* `IsRowVersion()` on a `uint` property maps to `xmin` and is not created as a column. `Dipemat.Api` also references `Microsoft.EntityFrameworkCore.Design` (private assets) so the EF tools can use it as startup project, and a local tool manifest `backend/dotnet-tools.json` pins `dotnet-ef`.

`02` changes the base class to `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>` and adds the `OwnerUserId` relationship with `Restrict` in its own migration. Nothing here has to be undone.

*Alternative:* a native PostgreSQL enum for `Status`. Rejected: ANALISI and the prompt require text, and a check constraint gives the same protection with simpler migrations.

### D9 — One connection role for now
This change uses a single database connection setting. The separate migration, application and platform roles, RLS and the grants belong to `02`, which also splits the setting. Until then, the application connects with the Compose database user. **This is acceptable only for local development.** No studio data exists yet.

### D10 — Migrate and seed commands
The Api executable accepts `db migrate` and `db seed`. When the arguments start with a command, it builds the host, runs the command in a DI scope, and exits with 0 or non-zero without starting the web server. `02` adds the SuperAdmin command to the same dispatcher. The environment comes from the usual `DOTNET_ENVIRONMENT` or `ASPNETCORE_ENVIRONMENT`. It defaults to Production, so a forgotten variable seeds `Draft`, which is the safe direction. A command run with `--no-launch-profile` gets exactly the environment that the caller sets, and the README shows both forms.

Neither host migrates at startup.

*Alternatives:* a separate tool project (an extra project that ANALISI §3 does not list), or migrating at startup (it races between Api and Worker, and needs schema rights at run time, which D9 and `02` remove).

### D11 — Seeder
In one transaction, the seeder takes a PostgreSQL transaction-level advisory lock, reads the existing codes among `TN-01`…`TN-10`, and inserts only the missing ones. The status is `Available` when `IHostEnvironment.IsDevelopment()`, otherwise `Draft`. There are no updates or deletes. The lock makes concurrent runs wait instead of failing, and the unique indexes remain the final guard. If a retrying execution strategy is enabled, the transaction runs inside it. The command reports only counts and codes, never keys.

*Alternative:* EF `HasData`. Rejected: it needs fixed keys committed in migrations, which breaks key randomness, and later migrations could overwrite data.

### D12 — OpenAPI
`Microsoft.AspNetCore.OpenApi` generates the document, which is mapped only in Development (`/openapi/v1.json`) and includes only `/api/v1` routes. The export is `backend/openapi/v1.json`. A test fetches the document through `WebApplicationFactory`, normalizes it (no `servers`, stable formatting and line endings) and compares it with the file. Setting `UPDATE_OPENAPI=1` makes the same test rewrite the file.

*Alternative:* build-time document generation. Rejected: it runs the application entry point during the build, which conflicts with startup configuration validation.

### D13 — Tests
The tests use xunit.v3, with Testcontainers running the same PostgreSQL image as Compose (read from `docker-compose.yml`). *Checked:* xunit.v3 4.x runs on Microsoft Testing Platform, which the .NET 10 SDK only uses with `"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`; the VSTest packages are not referenced. One container is shared per run, and each test class that needs isolation gets its own database. API tests use `WebApplicationFactory<Program>` with a captured log sink for the secrecy assertions. The "database down" cases point the connection string at a closed port, so they need no container control.

Architecture tests check both the compiled assembly references and the `.csproj` files (project, package and framework references). The assembly check alone misses a reference that is declared but not yet used. This needs no architecture-test library. No assertion library with a commercial license is added.

## Risks / Trade-offs

- [The .NET 10 SDK is missing and the Docker engine is off] → The first task checks both and stops with instructions. Installing an SDK is the user's action. The target framework is not lowered.
- [Package APIs differ from this design, notably Mediator registration and the `xmin` mapping in the Npgsql provider] → Check the official docs at install time, record the versions and licenses in the README, and correct this design if needed.
- [A single superuser-like connection until `02`] → It is limited to local development (D9). `02` must land before any environment holds real data.
- [`internal_error`, `invalid_request` and `/api/v1/health` are not in ANALISI §9] → They are listed in the proposal. The frontend should treat unknown codes with its generic message.
- [A Development seed leaves tenants `Available` without the phone line and AI key that ANALISI §4 requires first] → This is intended for development only. Every other environment seeds `Draft`.
- [Port 5432 may be taken by a local PostgreSQL] → The host port is configurable in `.env`.

## Migration Plan

This is a greenfield addition. The initial migration creates only `Tenants`, and nothing is deployed. Locally, a rollback means removing the Compose volume and running `db migrate` and `db seed` again. The idempotent SQL script for releases belongs to `08-phase1-e2e-hardening`.
