# Data Model and Persistence

**Document version:** 1.0.17
**Status:** Issue #8 provider-neutral relational model approved; Product/Deployment Domain and Application lifecycle increments implemented; initial EF Core Infrastructure persistence, repositories, transactional audit and provider mappings validated against SQL Server, MySQL and PostgreSQL; remaining catalogue/evidence mappings and provider-specific migrations pending
**Last updated:** 2026-12-23

## Database providers

The solution supports Microsoft SQL Server, MySQL and PostgreSQL. Provider parity is a release requirement: a business rule must not behave differently because a deployment uses a different relational engine.

## Persistence boundaries

KUKULCAN.SharedKernel.Database is the shared persistence foundation. Concrete EF Core providers and provider-specific migrations remain explicit in the consuming solution. The Tenants database is owned and operated by the independent central SaaS service.

External evidence-storage operations persist a required foreign key to the exact `EvidenceStorageLocation` used as their destination. The provider and logical location codes are retained as immutable operation-time snapshots for historical traceability; they do not replace the foreign key. The referenced location and evidence version must belong to the same catalogue.

SaaS consumers access tenant catalogue information exclusively through the Tenants HTTP API. They must not reference Tenants persistence assemblies, connect to its database, reuse its credentials or query its tables directly. This preserves the central catalogue as the sole authority and prevents bypassing API authorization, invariants, auditing and compatibility guarantees.

## Current structural projects

| Project | Intended responsibility |
|---|---|
| Tenants.Infrastructure | Persistence adapters and infrastructure implementations |
| Tenants.Migrations.SqlServer | SQL Server migration assembly |
| Tenants.Migrations.MySql | MySQL migration assembly |
| Tenants.Migrations.PostgreSql | PostgreSQL migration assembly |

## Approved relational design — Issue #8

The authoritative provider-neutral model is documented in [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). It consolidates the 66 numbered approved Issue #8 decisions and the subsequent approved clarifications on initial-registration evidence storage, conditional ContractPeriod calendar references, ActorReference persistence, immutable evidence-retention policy versioning, primary evidence-storage location tracking, and explicit linkage from disposal, migration and replica records to their exact external storage operations, and the Product/Deployment publication lifecycle. Product and Deployment are created as Draft; explicit publication activates them and freezes their business codes. Draft records cannot participate in operational relationships. Product and Deployment Domain aggregates and the eight initial Application lifecycle commands are implemented; the initial Infrastructure increment implements Product/Deployment EF Core mappings, Product/Deployment repositories, SaaS Deployment reservation, durable AuditEvent and aggregate sequence persistence, provider-specific binary code collations, explicit serializable unit-of-work transactions, optimistic concurrency and provider constraint translation. Remaining catalogue/evidence mappings and migrations are not implemented.

The specification defines:
- Separate SaaS central and On-Premises local catalogue profiles.
- Product, Deployment, Tenant, DeploymentTenant and TenantProductContract/ContractPeriod.
- Legal identity/location versions and territorial calendar versions.
- Append-only AuditEvent and ActorReference persisted as immutable snapshots of ActorType, ActorId, ActorSource and optional DisplayReference; no external identity foreign keys.
- TenantRequest, RegistrationReference, TenantRequestTarget, TenantEvidence and TenantEvidenceVersion.
- Stable EvidenceRetentionPolicy identities and immutable EvidenceRetentionPolicyVersion records; exceptions and evaluations reference exact versions; disposal authorization and execution.
- External storage locations, operations, migrations and replicas; TenantEvidenceVersion.PrimaryStorageLocationId identifies the current verified primary, is nullable only before a verified primary copy exists, and becomes required once the evidence version is available. Replicas remain separate, use Replica-purpose locations and cannot share the current primary location. EvidenceDisposalAuthorization covers every extant physical copy through immutable, append-only EvidenceDisposalTarget records; each target is linked to one exact EvidenceDisposalExecution and Dispose operation. EvidenceStorageMigration and EvidenceStorageReplica retain exact Upload/copy and Verify operation references. Composite integrity preserves evidence-version and location consistency.
- UUID/GUID identity, provider-neutral types, temporal constraints, optimistic concurrency, FKs, uniqueness and index requirements.

For initial SaaS registration, evidence storage operations may be recorded before Tenant creation: RegistrationReference is the ownership context while TenantId is null. Approval creates the Tenant, links the request and RegistrationReference, and assigns TenantId to the related operations atomically and audibly; RegistrationReference remains immutable provenance. The exact constraints and recovery rules are defined in the relational model.

Retention-policy rule changes create new immutable EvidenceRetentionPolicyVersion records; historical exceptions and evaluations continue to reference the exact versions used. Product and Deployment Domain aggregates and their first eight Application lifecycle commands are implemented as test-driven increments. Application defines repository, unit-of-work and audit-writer ports; handlers coordinate validation, audit drafts and transactional command execution. The initial Infrastructure increment now implements concrete Product/Deployment repositories, transaction handling, persistent audit-event writing and sequence allocation, EF Core mappings, and database-enforced uniqueness/concurrency for the implemented aggregates. It has been validated against SQL Server, MySQL and PostgreSQL. Remaining catalogue/evidence persistence, storage adapters, provider-specific migrations and other runtime behavior are not implemented.

## Integrity and provider parity

All required relationships and uniqueness rules must be enforced within each catalogue. Composite constraints preserve Tenant/Product/Deployment/contract consistency. Temporal non-overlap and conditional uniqueness must remain safe under concurrent writes; application-only prechecks are insufficient. Polymorphic references are validated transactionally by Infrastructure.

Provider mappings may differ in physical UUID, Unicode, JSON, timestamp, filtered-index, locking and DDL mechanisms, but must preserve equivalent semantics. Integration tests must verify the same invariants against SQL Server, MySQL and PostgreSQL.

## Transactions and external storage

Catalogue mutations, optimistic concurrency and their audit events commit atomically in one local relational transaction. Contract changes and affected operational associations are coordinated transactionally. Initial On-Premises installation creates its Deployment, local Tenant and protected association and publishes the Deployment atomically.

Evidence binaries remain outside the relational database. Durable storage-operation records are committed relationally; external storage calls run outside open relational transactions and are recovered through idempotent processing/reconciliation. No distributed transaction is assumed.

Evidence disposal execution records a required foreign key to the exact durable `EvidenceStorageOperation` of type `Dispose`, which itself must reference the exact `EvidenceDisposalTarget` being disposed. Dispose operations require `EvidenceDisposalTargetId`; Upload/Verify operations must leave it null. The operation, target and execution must reference the same `TenantEvidenceVersion` and `EvidenceStorageLocation`; one target has at most one durable Dispose operation and one execution identity. At most one Pending/Approved authorization may exist per evidence version. Retries recover the same durable operation/execution identity idempotently. Provider mappings enforce same-version and same-location integrity through composite candidate keys/foreign keys or equivalent transactional constraints. Target identity fields are immutable while progress is audited.

Each `EvidenceStorageMigration` also retains required foreign keys to its exact `Upload`/copy and `Verify` operations. Both operations must belong to the migration's `TenantEvidenceVersion` and reference its target `EvidenceStorageLocation`; composite keys/foreign keys or equivalent provider constraints enforce the evidence-version, target-location and operation-type match.

Each `EvidenceStorageReplica` retains required foreign keys to its exact `Upload`/copy and `Verify` operations. The copy operation must be of type `Upload`, the verification operation must be of type `Verify`, and both must belong to the replica's `TenantEvidenceVersion` and reference its exact `EvidenceStorageLocation`. Each operation reference is unique to one replica. Composite keys/foreign keys or equivalent provider constraints enforce the evidence-version, destination-location and operation-type match.

Evidence disposal is coordinated by an immutable, append-only inventory of physical copies. A request blocks new copy/replica-creation/migration operations for that evidence version; existing operations that may create or move copies must be completed or reconciled before approval. Each EvidenceDisposalTarget identifies one exact object by its logical storage location and opaque object reference. A composite FK guarantees its evidence version matches the authorization; conditional uniqueness guarantees one active authorization per version and one Dispose operation per target without imposing provider-specific null semantics. Reconciliation may append newly discovered targets without changing prior entries. Each target has at most one durable execution and exact Dispose operation; partial successes are retained, and the authorization completes only after every target in the reconciled inventory succeeds. The detailed relational constraints are authoritative in the provider-neutral model.

## Configuration and secrets

Connection strings and credentials are supplied by deployment configuration or secret management. They must not be committed, logged or returned by the API. Provider selection and connection configuration must be explicit and validated at startup.

## Remaining implementation work

The Domain and Application increments implement Product/Deployment lifecycle aggregates and eight lifecycle commands. The initial Infrastructure increment implements EF Core persistence for Product and Deployment, Product/Deployment repositories, durable AuditEvent records and aggregate sequence allocation, a SaaS Deployment reservation table, provider-specific binary collations, optimistic concurrency, serializable unit-of-work transactions and translation of provider unique-constraint violations. The implementation was exercised against disposable SQL Server 2022 CU14, MySQL 8.4 and PostgreSQL 16 databases.

The Infrastructure test suite reports 87.42% line coverage and 48.78% branch coverage for the Infrastructure assembly. These figures are scoped to that assembly and do not represent whole-solution coverage. Remaining work includes the other catalogue/evidence aggregates and mappings, external evidence-storage adapters/workers, provider-specific migrations and migration parity verification. Migration projects are selected by provider but no migrations have been authored or applied. Startup migration and seeding are explicitly disabled; schema evolution remains a controlled operation owned by Issue #9. Domain-event dispatch is intentionally not configured: the unit of work fails fast if a tracked entity emits domain events. Automatic database retry strategies are disabled because the unit of work uses explicit Serializable transactions. The ODT companion is synchronized from this approved Markdown version.
