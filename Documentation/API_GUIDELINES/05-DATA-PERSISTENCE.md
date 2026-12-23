# Data Model and Persistence

**Document version:** 1.0.2
**Status:** Issue #8 provider-neutral relational model approved and consolidated; provider-specific schema/migrations remain assigned to Issue #9
**Last updated:** 2026-12-23

## Database providers

The solution supports Microsoft SQL Server, MySQL and PostgreSQL. Provider parity is a release requirement: a business rule must not behave differently because a deployment uses a different relational engine.

## Persistence boundaries

KUKULCAN.SharedKernel.Database is the shared persistence foundation. Concrete EF Core providers and provider-specific migrations remain explicit in the consuming solution. The Tenants database is owned and operated by the independent central SaaS service.

SaaS consumers access tenant catalogue information exclusively through the Tenants HTTP API. They must not reference Tenants persistence assemblies, connect to its database, reuse its credentials or query its tables directly. This preserves the central catalogue as the sole authority and prevents bypassing API authorization, invariants, auditing and compatibility guarantees.

## Current structural projects

| Project | Intended responsibility |
|---|---|
| Tenants.Infrastructure | Persistence adapters and infrastructure implementations |
| Tenants.Migrations.SqlServer | SQL Server migration assembly |
| Tenants.Migrations.MySql | MySQL migration assembly |
| Tenants.Migrations.PostgreSql | PostgreSQL migration assembly |

## Approved relational design — Issue #8

The authoritative provider-neutral model is documented in [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). It consolidates the 66 approved Issue #8 decisions.

The specification defines:
- Separate SaaS central and On-Premises local catalogue profiles.
- Product, Deployment, Tenant, DeploymentTenant and TenantProductContract/ContractPeriod.
- Legal identity/location versions and territorial calendar versions.
- Append-only AuditEvent and ActorReference.
- TenantRequest, RegistrationReference, TenantRequestTarget, TenantEvidence and TenantEvidenceVersion.
- Retention policies, exceptions, evaluations, disposal authorization and execution.
- External storage locations, operations, migrations and replicas.
- UUID/GUID identity, provider-neutral types, temporal constraints, optimistic concurrency, FKs, uniqueness and index requirements.

The model is approved at the logical design level. It does not claim that entities, EF Core mappings, database objects, migrations, repositories, storage adapters or runtime behavior have been implemented.

## Integrity and provider parity

All required relationships and uniqueness rules must be enforced within each catalogue. Composite constraints preserve Tenant/Product/Deployment/contract consistency. Temporal non-overlap and conditional uniqueness must remain safe under concurrent writes; application-only prechecks are insufficient. Polymorphic references are validated transactionally by Infrastructure.

Provider mappings may differ in physical UUID, Unicode, JSON, timestamp, filtered-index, locking and DDL mechanisms, but must preserve equivalent semantics. Integration tests must verify the same invariants against SQL Server, MySQL and PostgreSQL.

## Transactions and external storage

Catalogue mutations, optimistic concurrency and their audit events commit atomically in one local relational transaction. Contract changes and affected operational associations are coordinated transactionally. Initial On-Premises installation creates its Deployment, local Tenant and protected association atomically.

Evidence binaries remain outside the relational database. Durable storage-operation records are committed relationally; external storage calls run outside open relational transactions and are recovered through idempotent processing/reconciliation. No distributed transaction is assumed.

## Configuration and secrets

Connection strings and credentials are supplied by deployment configuration or secret management. They must not be committed, logged or returned by the API. Provider selection and connection configuration must be explicit and validated at startup.

## Not yet implemented

Issue #8 has approved the logical relational design only. Provider-specific schema/migration conventions, concrete EF Core mappings, DDL and cross-provider migration verification remain assigned to Issue #9. No tenant schema or migration implementation is claimed by this document.
