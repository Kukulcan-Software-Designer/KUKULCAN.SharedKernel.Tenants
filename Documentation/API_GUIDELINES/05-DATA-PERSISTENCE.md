# Data Model and Persistence

**Document version:** 1.0.0
**Status:** Persistence strategy baseline; relational model pending M3
**Last updated:** 2026-12-21

## Database providers
The solution is planned to support Microsoft SQL Server, MySQL and PostgreSQL. Provider parity is a release requirement: a business rule must not behave differently because a deployment uses a different relational engine.

## Persistence boundaries
KUKULCAN.SharedKernel.Database is the shared persistence foundation. Concrete EF Core providers and provider-specific migrations remain explicit in the consuming solution. The repository has separate migration projects for SQL Server, MySQL and PostgreSQL.

## Current structural projects
| Project | Intended responsibility |
|---|---|
| Tenants.Infrastructure | Persistence adapters and infrastructure implementations |
| Tenants.Migrations.SqlServer | SQL Server migration assembly |
| Tenants.Migrations.MySql | MySQL migration assembly |
| Tenants.Migrations.PostgreSql | PostgreSQL migration assembly |

## Data design requirements
- Define keys, relationships, uniqueness and indexes in a provider-neutral model.
- Define product/deployment/tenant isolation explicitly.
- Specify lifecycle and audit persistence.
- Avoid provider-specific behavior leaking into domain rules.
- Define transaction, concurrency and migration rollback expectations.
- Verify schema and migration parity on all three providers.

## Configuration and secrets
Connection strings and credentials are supplied by deployment configuration or secret management. They must not be committed, logged, or returned by the API. Provider selection and connection configuration must be explicit and validated at startup.

## Not yet implemented
No approved tenant schema, entity mapping, migration, seed strategy, tenant-specific index or persistence integration test is present in the initial scaffold. The database projects currently establish intended assembly boundaries only.
