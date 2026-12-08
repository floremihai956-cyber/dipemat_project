# tenant-registry Specification

## Purpose

Defines the pool of tenants, the reserved spaces that dental studios are assigned to: what a tenant record guarantees, how the database that holds it is created, and how the initial tenants are seeded.

## Requirements

### Requirement: Database creation from migrations
An explicit command SHALL bring a database to the current schema using versioned migrations, starting from an empty database. Running it on an up-to-date database SHALL change nothing. The command MUST exit with a non-zero code if it fails.

#### Scenario: Empty database
- **WHEN** the migrate command runs against an empty database
- **THEN** it succeeds and the tenant storage exists

#### Scenario: Already up to date
- **WHEN** the migrate command runs a second time
- **THEN** it succeeds and leaves schema and data unchanged

#### Scenario: Database unreachable
- **WHEN** the migrate command cannot connect
- **THEN** it exits with a non-zero code

### Requirement: Tenant record
A tenant SHALL have an identifier, a code, a tenant key, a status, an optional studio name of at most 150 characters, an optional owner identifier, and optional reservation-expiry, assignment and activation times. All times SHALL be stored in UTC. The record MUST NOT hold a login or an email address.

#### Scenario: Unassigned tenant
- **WHEN** a tenant has just been seeded
- **THEN** its name, owner, reservation expiry, assignment time and activation time are all empty

### Requirement: Unique tenant code and key
Every tenant SHALL have a code of the form `TN-` followed by at least two digits, and a tenant key. The database MUST reject a second tenant with the same code or the same key.

#### Scenario: Duplicate code
- **WHEN** a tenant is saved with an existing code
- **THEN** the save fails and no row is added

#### Scenario: Duplicate key
- **WHEN** a tenant is saved with an existing tenant key
- **THEN** the save fails and no row is added

### Requirement: Tenant key secrecy
A tenant key SHALL be generated from a cryptographically secure random source with at least 128 bits of randomness, and MUST NOT be derived from the code or the identifier. It is an internal identifier, not a credential. It MUST NOT appear in URLs, API responses or logs.

#### Scenario: Seeded keys
- **WHEN** ten tenants are seeded into two separate empty databases
- **THEN** all twenty keys are different

#### Scenario: Seeding output
- **WHEN** the seed command reports its result
- **THEN** the output contains no tenant key

### Requirement: Tenant status
A tenant status SHALL be exactly one of `Draft`, `Available`, `Reserved`, `AwaitingOwner`, `Active`, `Suspended` or `Retired`, stored as that text. The database MUST reject any other value. Subscription expiry is not a tenant status.

#### Scenario: Readable storage
- **WHEN** an `Available` tenant is read with plain SQL
- **THEN** the status column holds the text `Available`

#### Scenario: Unknown status
- **WHEN** a direct SQL statement sets the status to `Expired`
- **THEN** the database rejects it

### Requirement: Concurrent update protection
When two operations change the same tenant starting from the same version, only the first SHALL succeed. The second MUST fail with a concurrency error and MUST NOT overwrite the first change.

#### Scenario: Stale update
- **WHEN** two sessions load the same tenant and both save a change
- **THEN** the second save fails and the stored row keeps the first change

### Requirement: Initial tenant pool
An explicit seed command SHALL ensure that tenants `TN-01` to `TN-10` exist, each with its own random tenant key. It MUST exit with a non-zero code if it fails.

#### Scenario: First seed
- **WHEN** the seed command runs on a migrated database with no tenants
- **THEN** exactly ten tenants exist, coded `TN-01` to `TN-10`

#### Scenario: Schema missing
- **WHEN** the seed command runs on a database that has not been migrated
- **THEN** it exits with a non-zero code and creates nothing

### Requirement: Seeded status depends on environment
Tenants created by seeding SHALL have status `Available` only when the environment is Development, and `Draft` in every other environment.

#### Scenario: Development seed
- **WHEN** the first seed runs in Development
- **THEN** all ten tenants are `Available`

#### Scenario: Production seed
- **WHEN** the first seed runs in Production, Staging or any other non-Development environment
- **THEN** all ten tenants are `Draft`

### Requirement: Non-destructive seeding
Seeding SHALL only insert tenants whose code is missing. It MUST NOT change or delete an existing tenant. Repeated or concurrent runs MUST NOT create duplicates.

#### Scenario: Second run keeps changes
- **WHEN** a seeded tenant's name and status are changed and seeding runs again
- **THEN** there are still ten tenants and the changed tenant keeps its name, status and key

#### Scenario: Different environment
- **WHEN** tenants seeded as `Draft` are seeded again in Development
- **THEN** they remain `Draft`

#### Scenario: Partial pool
- **WHEN** one seeded tenant is missing and seeding runs again
- **THEN** only that code is created

#### Scenario: Concurrent runs
- **WHEN** two seed runs execute at the same time on an empty pool
- **THEN** both finish successfully and exactly ten tenants exist

### Requirement: Open-ended pool
The tenant storage SHALL accept tenants beyond `TN-10` without any code or schema change, and seeding MUST leave them untouched.

#### Scenario: Eleventh tenant
- **WHEN** a tenant `TN-11` is added directly to the database and seeding runs again
- **THEN** `TN-11` is unchanged and eleven tenants exist
