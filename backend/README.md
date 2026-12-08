# Dipemat Segreteria — backend

ASP.NET Core (.NET 10) Api and Worker, PostgreSQL with EF Core. Layers: `Domain` (no dependencies) ← `Core` (use cases, depends only on Domain) ← `Infrastructure` (database, implements Core) ← `Api` / `Worker` (hosts).

## Prerequisites

- .NET SDK 10 (`dotnet --list-sdks` shows a `10.x` line). `global.json` pins the SDK.
- Docker with Compose (the engine must be running). The tests also start a PostgreSQL container.

Commands below are run from this `backend/` folder.

## Local services

PostgreSQL (with the pgvector extension available) and Mailpit run in Docker. Ports are bound to `127.0.0.1` only.

```powershell
Copy-Item .env.example .env      # then set POSTGRES_PASSWORD in .env (any value)
docker compose up -d --wait
```

| Service    | Address                                              |
| ---------- | ---------------------------------------------------- |
| PostgreSQL | `localhost:5432`, user and database `dipemat`        |
| Mailpit    | web `http://localhost:8025`, SMTP `localhost:1025`   |

Change a host port with `POSTGRES_PORT`, `MAILPIT_SMTP_PORT` or `MAILPIT_UI_PORT` in `.env`. Data lives in the `dipemat_postgres-data` volume and survives `docker compose down`. `docker compose down -v` deletes it.

## Secrets

Nothing secret is committed. `.env` feeds Docker Compose only: the .NET apps do not read it. They read **user secrets** (Api and Worker share one store) or environment variables. Set the connection string once, reusing the password from `.env`:

```powershell
$pw = (Select-String -Path .env -Pattern '^POSTGRES_PASSWORD=(.+)$').Matches[0].Groups[1].Value
dotnet user-secrets set "Database:ConnectionString" "Host=localhost;Port=5432;Database=dipemat;Username=dipemat;Password=$pw" --project Dipemat.Api
```

As an environment variable the same setting is `Database__ConnectionString`. If it is missing or malformed, the Api and the Worker stop at startup and name the setting without printing its value.

User secrets are only read in the Development environment. A host started without a launch profile defaults to Production.

## Packages

Versions are pinned centrally in `Directory.Packages.props`. The 11.x line of EF Core and ASP.NET Core targets .NET 11, so the 10.0.x line is used. Checked on nuget.org on 2026-12-01; all licenses are permissive.

| Package                                                   | Version | License    |
| --------------------------------------------------------- | ------- | ---------- |
| Microsoft.EntityFrameworkCore (Design, Relational)        | 10.0.15 | MIT        |
| Npgsql.EntityFrameworkCore.PostgreSQL                     | 10.0.4  | PostgreSQL |
| Microsoft.AspNetCore.OpenApi                              | 10.0.15 | MIT        |
| Microsoft.Extensions.* (Hosting, Options, HealthChecks)   | 10.0.15 | MIT        |
| Mediator.Abstractions, Mediator.SourceGenerator           | 3.0.2   | MIT        |
| FluentValidation (and DependencyInjectionExtensions)      | 12.2.0  | Apache-2.0 |
| xunit.v3                                                  | 4.0.3   | Apache-2.0 |
| Microsoft.AspNetCore.Mvc.Testing                          | 10.0.15 | MIT        |
| Testcontainers.PostgreSql                                 | 4.17.0  | MIT        |

Docker images: `pgvector/pgvector:0.8.7-pg18` and `axllent/mailpit:v1.34.1`.

## Create and seed the database

The Api and the Worker never change the database at startup. Two explicit commands do it. Both exit with 0 when done, 1 when they fail and 2 when used wrongly, and neither starts the web server.

```powershell
dotnet run --project Dipemat.Api -- db migrate   # apply the migrations (safe to repeat)
dotnet run --project Dipemat.Api -- db seed      # make sure tenants TN-01 to TN-10 exist
```

Seeding only inserts missing codes: it never changes or deletes an existing tenant, and it never prints tenant keys.

**Which status the tenants get depends on the environment.** `dotnet run` uses the `http` launch profile, which is Development: tenants are `Available`. In any other environment they are `Draft`. To choose the environment yourself, skip the profile and set the variable (outside Development, user secrets are not read, so also pass the connection string):

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:Database__ConnectionString = '<connection string>'
dotnet run --project Dipemat.Api --no-launch-profile -- db seed
```

With no environment variable and no profile the default is Production, which is the safe direction.

## Run

```powershell
dotnet run --project Dipemat.Api      # http://localhost:5080
dotnet run --project Dipemat.Worker
```

| Endpoint                          | Meaning                                                              |
| --------------------------------- | -------------------------------------------------------------------- |
| `GET /health/live`                | 200 while the process answers                                        |
| `GET /health/ready`               | 200 when the database accepts connections, 503 otherwise             |
| `GET /api/v1/health`              | Same as ready; reachable through the frontend `/api` proxy           |
| `GET /openapi/v1.json`            | API description, Development only                                    |

Both hosts start even if the database is down. Every error is `application/problem+json` with `code` and `correlationId`.

## Test

```powershell
dotnet build
dotnet test
```

The tests start a real PostgreSQL container with the image from `docker-compose.yml`, so Docker must be running. The first run pulls the images.

`openapi/v1.json` is the exported API description for the frontend. A test fails when it differs from what the Api describes. After changing an endpoint, regenerate it:

```powershell
$env:UPDATE_OPENAPI = '1'; dotnet test; Remove-Item Env:UPDATE_OPENAPI
```

In bash (Linux, macOS, Git Bash):

```bash
UPDATE_OPENAPI=1 dotnet test
```

## Migrations

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project Dipemat.Infrastructure --startup-project Dipemat.Api --output-dir Persistence/Migrations
```
