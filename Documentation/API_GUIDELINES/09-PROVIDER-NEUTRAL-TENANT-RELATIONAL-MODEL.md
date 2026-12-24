# Provider-Neutral Tenant Relational Model

**Document version:** 1.0.36

**Status:** Issue #8 — relational model and prior increments consolidated; Product/Deployment, Tenant identity/profile, legal identity/version, Tenant location/version/purpose, TenantSuspension and TenantReactivationRequest Domain/EF mappings implemented; suspension creation and reactivation request/evidence/review/authorization/execution Application workflow implemented with transactional audit and provider-compatible one-open-request uniqueness; cause/evidence verification and fresh execution blockers are persisted; Auth, evidence and eligibility adapters remain fail-closed; trusted HTTP endpoints and the broader suspension request/approval workflow remain pending; direct reactivation entry points are internal to the trusted Application assembly; On-Premises cardinality, location lookup indexes and polymorphic AuditEvent aggregate/actor validation remain pending; TerritorialCalendar design approved but implementation, resolver, FK compatibility and provider migrations remain pending

**Last updated:** 2026-12-24

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-23 | Consolidated the 66 approved Issue #8 decisions into a provider-neutral relational model covering catalogue entities, relationships, temporal integrity, audit, requests, evidence retention and external storage. |
| 1.0.1 | 2026-12-23 | Reconciled the one-SaaS-Deployment-per-Product cardinality, composite Tenant/Product/Deployment/contract foreign keys and Tenant–Product-wide ContractPeriod non-overlap invariant. |
| 1.0.2 | 2026-12-23 | Made TenantLocation structured address fields and canonical code scope explicit in the logical model. |
| 1.0.3 | 2026-12-23 | Aligned ContractPeriod persistence with functional natural-date semantics and retained the applicable location/calendar versions for historical reconstruction. |
| 1.0.4 | 2026-12-23 | Made the Tenant and territorial-calendar consistency rules for ContractPeriod's historical location/calendar references explicit. |
| 1.0.5 | 2026-12-23 | Defined pre-Tenant evidence storage ownership through RegistrationReference, transactional Tenant assignment, immutability, audit and recovery constraints. |
| 1.0.6 | 2026-12-23 | Made ContractPeriod calendar references conditional: required for grace periods and optional for ordinary contractual periods, while retaining the mandatory historical location reference. |
| 1.0.7 | 2026-12-23 | Defined ActorReference as an immutable persisted snapshot of its complete actor identity components across audit, request and evidence records. |
| 1.0.8 | 2026-12-23 | Separated stable EvidenceRetentionPolicy identity from immutable EvidenceRetentionPolicyVersion records and made exceptions/evaluations reference exact versions. |
| 1.0.9 | 2026-12-23 | Materialized the current primary evidence-storage location on TenantEvidenceVersion, with verified-copy availability, explicit replica separation and audited verified location changes. |
| 1.0.10 | 2026-12-23 | Required each EvidenceStorageOperation to reference its exact same-catalogue destination EvidenceStorageLocation and retained provider/location codes as immutable operation-time snapshots. |
| 1.0.11 | 2026-12-23 | Linked EvidenceDisposalExecution to its exact Dispose EvidenceStorageOperation and enforced same-evidence-version integrity. |
| 1.0.12 | 2026-12-23 | Linked each EvidenceStorageMigration to its exact Upload/copy and Verify operations at the target location, enforcing same-evidence-version and target-location integrity. |
| 1.0.13 | 2026-12-23 | Linked each EvidenceStorageReplica to its exact Upload/copy and Verify operations at its replica location, enforcing same-evidence-version, same-location and operation-type integrity. |
| 1.0.14 | 2026-12-23 | Added EvidenceDisposalTarget as an immutable, append-only and reconcilable inventory of every physical copy covered by a disposal authorization; defined storage-operation blocking, inventory closure and per-copy execution integrity. |
| 1.0.15 | 2026-12-23 | Enforced one active disposal authorization per evidence version and exact EvidenceStorageOperation-to-target linkage, including conditional Dispose target requirements and immutable inventory identity with audited progress. |
| 1.0.16 | 2026-12-23 | Made authorization-to-target evidence-version integrity explicit through a composite foreign key and defined provider-equivalent conditional uniqueness for active authorizations and Dispose-operation target references. |
| 1.0.17 | 2026-12-23 | Defined explicit Draft-to-Active publication for Product and Deployment, post-publication code immutability, audited lifecycle transitions and the rules preventing unpublished catalogue records from participating in operational relationships. |
| 1.0.18 | 2026-12-23 | Reconciled the design-to-implementation boundary with the first completed Domain increment for Product and Deployment, and identified the remaining implementation work. |
| 1.0.19 | 2026-12-23 | Records the eight implemented Product/Deployment Application lifecycle commands, transactional orchestration contracts and audit drafts; clarifies that concrete Infrastructure persistence, durable audit and database enforcement remain pending. |
| 1.0.20 | 2026-12-23 | Records the initial Product/Deployment EF Core mappings and repositories, durable audit sequence, SaaS Deployment reservation, provider-specific binary collations, serializable unit of work and cross-provider validation; distinguishes remaining model mappings and migrations. |
| 1.0.21 | 2026-12-23 | Defines the immutable Tenant catalogue profile and separates SaaS lifecycle state into the one-to-one SaaSTenantLifecycle table; On-Premises Tenant records have no lifecycle row or State column. Records the completed Tenant identity/lifecycle Domain and EF Core persistence increment. |
| 1.0.22 | 2026-12-23 | Defines stable TenantLegalIdentity records and immutable TenantLegalIdentityVersion history, temporal closure, actor/provenance snapshots, current-identifier uniqueness and provider-neutral mappings/repository implementation. |
| 1.0.23 | 2026-12-23 | Makes the at-most-one-current-version marker explicit and requires aggregate current-version selection and version ordering to be independent of EF Core navigation materialization order. |
| 1.0.24 | 2026-12-23 | Records the Tenants physical schema convention: SQL Server/PostgreSQL use schema `Tenants`; MySQL leaves schema metadata unset and uses the database selected by the connection string, matching the i18n provider implementation. |
| 1.0.25 | 2026-12-23 | Separates stable TenantLocation identity from immutable temporal TenantLocationVersion records; moves Main designation and Legal/Fiscal/Operational purposes to version-specific data and defines provider-neutral current Main/Legal uniqueness markers and restrictive relationships. |
| 1.0.26 | 2026-12-23 | Defines and implements the immutable structured TenantLocationAddress value object, required IANA TZDB TimeZoneId, optional TerritorialCalendarVersionId GUID snapshot and provider-neutral EF Core address/time-zone/calendar-reference columns; records that the calendar FK and jurisdiction/scope compatibility validation depend on the later calendar aggregate. |
| 1.0.27 | 2026-12-23 | Specifies territorial calendar scope and territory identity, versioned ordinary working-week definitions, immutable published calendar-day exceptions, territorial compatibility with TenantLocationVersion, publication/supersession rules and relational integrity requirements. |
| 1.0.28 | 2026-12-23 | Defines authoritative territory resolution through an Application port, immutable calendar-assignment snapshots and current-versus-historical calendar-version references; replaces obsolete TenantLocationType index guidance with indexes matching the approved location/version/purpose model. |
| 1.0.29 | 2026-12-23 | Consolidates the approved complete territorial hierarchy resolver contract, effective national/territorial holiday sets, configurable working-week grace calculation, explicit calendar-version adoption, first-publication initialization exception, aggregate concurrency for Draft day edits and non-redundant calendar-day indexing. |
| 1.0.30 | 2026-12-24 | Reconciles implementation status with the current Domain and EF Core code: records TenantLocation persistence, the SaaS Deployment reservation-table mechanism, implemented and pending indexes, unimplemented On-Premises cardinality enforcement, and the remaining polymorphic AuditEvent aggregate/actor validation gaps. |
| 1.0.31 | 2026-12-24 | Clarifies the implementation boundary: TenantLocation Domain and EF mappings are implemented, TenantLegalIdentity has its Application repository port/adapter, while TenantLocation maintenance and legal-identity use cases/endpoints remain pending. |
| 1.0.32 | 2026-12-24 | Separates implemented Tenant lifecycle state-transition primitives and persistence from the pending authorized administrative workflows; documents the unguarded direct Suspended-to-Active transition as an implementation gap. |
| 1.0.33 | 2026-12-24 | Restricts the low-level Activate method to PendingActivation, closing direct Suspended-to-Active mutation; the approved reactivation request/review/authorization/execution workflow remains pending. |
| 1.0.34 | 2026-12-24 | Adds TenantSuspension and TenantReactivationRequest persistence, exact composite suspension references, immutable evidence snapshots, latest-suspension FK, provider-compatible open-request uniqueness and the Application reactivation workflow; external authorization/eligibility adapters remain fail-closed. |
| 1.0.35 | 2026-12-24 | Records transactional suspension creation, cause/evidence verification during review and execution, the expanded persisted blocker snapshot and fresh blocker validation before atomic reactivation; external adapters remain fail-closed. |
| 1.0.36 | 2026-12-24 | Reconciles the implementation summary with the delivered reactivation workflow and records the approved functional independence of Tenants from Auth/HostAuth and the production HTTP integration gate. |

## 1. Purpose, scope and normative status

This document is the authoritative technical specification for GitHub Issue #8, **Design the provider-neutral tenant relational model**. It consolidates the 66 numbered decisions approved for the issue and the subsequent approved clarifications on evidence storage before initial Tenant creation, conditional ContractPeriod calendar references, ActorReference persistence, immutable evidence-retention policy versioning, primary evidence-storage location tracking and explicit relationships between storage migrations and replicas and their exact copy/verification operations. It defines the logical relational model, identifiers, cardinalities, integrity constraints, indexes, temporal rules, profile isolation and persistence behavior required before provider-specific migrations are designed.

This is the authoritative design specification for the full relational model. Implementation is proceeding in independent, test-driven increments. Product and Deployment Domain aggregates implement their Draft/Active/Inactive lifecycle, explicit publication and post-publication code immutability. The Application layer implements eight lifecycle commands for these aggregates, with expected-version checks where applicable, cross-aggregate validation, audit-event drafts and transaction orchestration through ports. Concrete Product/Deployment repositories, the TenantLegalIdentity repository port/adapter, unit-of-work and audit adapters, durable AuditEvent storage and sequence allocation, EF Core mappings, database-level uniqueness and optimistic concurrency are implemented. Tenant identity/profile and low-level SaaS lifecycle state-transition primitives, legal identity/version and location/version/purpose/address/time-zone Domain models and their initial EF Core mappings are implemented. The Tenant lifecycle methods provide low-level state transitions; the suspension-record creation command and the reactivation request/evidence/review/authorization/rejection/execution Application workflow, transactional audit and execution-time blocker revalidation are implemented. Auth/HostAuth, authoritative evidence and eligibility adapters remain fail-closed, and trusted HTTP endpoints plus the broader suspension request/approval workflow remain pending. In particular, SaaSTenantLifecycle.Activate() permits only PendingActivation → Active and rejects Suspended → Active; reactivation is performed only through the controlled Application workflow. TenantLocationVersion persists an immutable structured address, a required IANA TZDB TimeZoneId and an optional TerritorialCalendarVersionId GUID snapshot. The calendar identifier remains a nullable scalar reference until the TerritorialCalendar aggregate and its relational FK/compatibility enforcement are implemented. The calendar specification defines jurisdiction, territorial scope/code, effective national-and-territorial holiday sets, versioned WorkingWeekMask, immutable published date overrides, explicit version adoption, the full canonical territorial hierarchy resolver contract and aggregate-level concurrency for Draft day edits. The calendar design is approved; no calendar aggregate, resolver port/adapter, calendar FK enforcement or calendar tests have been implemented. The location slice has Domain tests, relational model tests and SQLite persistence tests. SQL Server, PostgreSQL and MySQL disposable-provider integration cases for Product/Deployment, legal identity and location are defined; all nine opt-in provider cases were skipped in the latest full Release run because their disposable-database connection variables were not configured. Provider model/schema generation tests for the three engines passed. The current TenantLocation EF mapping implements the unique location/version, current-version, current-Main and current-Legal indexes; EF Core also creates the Tenant FK lookup index by convention. The separately specified `(TenantId, ValidFromUtc)` history index and `TerritorialCalendarVersionId` lookup index are not present yet; the latter remains pending with the calendar FK. The current source also does not yet enforce exactly one On-Premises Tenant per installation or the single protected Tenant association for an On-Premises Deployment; DeploymentTenant and installation orchestration remain unimplemented. The current AuditEvent writer allocates and persists aggregate sequence numbers but does not independently validate the polymorphic AggregateType/AggregateId reference against the target aggregate or constrain ActorType to the approved Human/Service/System vocabulary; these remain implementation gaps against the normative audit constraint in section 8.1. Remaining aggregates and adapters, provider-specific migrations, API endpoints and remaining runtime behavior are pending. MUST, MUST NOT, SHOULD and MAY express requirement strength.

### 1.1 Scope

- SaaS and On-Premises relational profiles and isolation.
- Product, Deployment, Tenant and commercial/operational relationships.
- Primary keys, alternate keys, foreign keys, uniqueness, indexes and provider-neutral data types.
- Lifecycle, temporal validity, audit and optimistic concurrency.
- Legal identity and location history, territorial calendar versions.
- Registration requests, targets, evidence and evidence versioning.
- Evidence retention policies, exceptions, evaluations and disposal authorization.
- External evidence storage operations, locations, migration and replicas.
- Provider parity across SQL Server, MySQL and PostgreSQL.

### 1.2 Related specifications and ownership

- [Architecture and Deployment Model](../ARCHITECTURE.md) defines deployment architecture and high-level SaaS/On-Premises cardinalities.
- [Functional Model and Lifecycle](03-FUNCTIONAL-MODEL.md) defines functional contract, registration, lifecycle, location and calendar behavior.
- [Tenant Identity, Lifecycle and Retention](02-TENANT-IDENTITY-LIFECYCLE.md) defines Tenant identity and lifecycle invariants.
- [Technical Boundaries and Component Responsibilities](08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md) defines layer boundaries, transactions, concurrency, provider configuration and integration responsibilities.
- Issue #9 owns provider-specific schema/migration conventions and parity verification. Issue #8 defines logical semantics, not vendor-specific DDL.
- Issues #10–#12 own HTTP, service authorization, audit transport and error contracts as applicable.

Functional specifications define observable behavior; this document defines the persistence invariants needed to preserve it.

## 2. Catalogue profiles and isolation

### 2.1 SaaS central catalogue

The SaaS profile is one central relational catalogue owned by the independently deployed Tenants service.

- It contains SaaS Product, Deployment, Tenant, commercial contracts, operational associations and histories.
- TenantId is globally unique within this central identity authority.
- A Tenant may contract multiple Products and may be associated with multiple Deployments of those contracted Products.
- Each SaaS Deployment belongs to exactly one Product and may serve multiple Tenants.
- The central catalogue is the only SaaS Tenant authority. Product-local shadow catalogues and direct consumer persistence access are prohibited.
- No On-Premises installation records are stored in the SaaS catalogue.

### 2.2 On-Premises local catalogue

Each On-Premises installation has an independent local relational catalogue and exactly one local Tenant.

- The local Tenant and its identifiers are generated and protected during installation.
- The local Tenant is independent of SaaS identities and other On-Premises installations; IDs are not imported, shared, transferred or reused across profiles.
- The local Deployment is an On-Premises Deployment and is associated with exactly one local Tenant.
- No central SaaS catalogue, SaaS TenantProductContract or Internet dependency is required for local tenant resolution.
- The local profile does not contain SaaS catalogue rows or act as a replica/shadow of the central catalogue.

### 2.3 Physical separation

SaaS and On-Premises use separate database/catalogue authorities, connections and credentials. They MUST NOT share tables, schemas, connections or credentials to combine profiles. Each profile may use provider-specific physical mappings, but must preserve the same applicable logical semantics. Cross-profile foreign keys and references are prohibited.

## 3. Common relational conventions

### 3.1 Identifiers and codes

- Entity primary identifiers use UUID/GUID values. IDs are permanent, immutable, never reassigned or reused within their identity authority.
- Business codes are separate from UUID identifiers.
- Codes are normalized before validation and uniqueness checks. Their canonical alphabet is uppercase ASCII letters, digits, dot and underscore where permitted by the code type. Provider collation must not determine code equality. This applies to ProductCode, DeploymentCode, CalendarCode, PolicyCode and other approved code fields.
- ProductCode, DeploymentCode, CalendarCode and PolicyCode have a maximum length of 64 characters. This limit is part of the provider-neutral logical contract and MUST be enforced consistently by SQL Server, MySQL and PostgreSQL mappings.
- Original input may be retained for provenance, but canonical normalized values govern equality and uniqueness.
- ProductCode is globally unique within the SaaS catalogue and immutable after Product publication.
- DeploymentCode is unique within its Product. CalendarCode and PolicyCode are unique within their catalogue.

### 3.2 Logical data types

| Logical type | Required meaning |
|---|---|
| UUID/GUID | Stable entity identifiers and references |
| Short Unicode text | Bounded names, descriptions, labels and codes, with explicit maximum length |
| Long Unicode text | Extended descriptions and reasons, with explicit operational limits |
| Date | Calendar date without implicit time-zone conversion |
| UTC timestamp | UTC instant with normalized precision across providers |
| Decimal | Explicit precision and scale; no provider-default inference |
| Integer / Int64 | Counters, sequence numbers and version values with defined range |
| Normalized text | Canonical state, type and classification values independent of collation |
| JSON | Validated structured historical/policy details using a provider-neutral contract |
| Fixed-length binary | Hash values with a defined algorithm and byte length |

The maximum length of ProductCode, DeploymentCode, CalendarCode and PolicyCode is fixed at 64 characters. Other text-field maximum lengths, decimal precision/scale and timestamp precision MUST be fixed in provider mapping before migrations. Vendor-only types or semantics MUST NOT leak into Domain or Application.

### 3.3 Relationships and deletion

- Relational foreign keys are enforced within each catalogue.
- Required relationships are NOT NULL; nullable relationships require an explicit functional reason.
- Physical deletion is restricted for entities with relationships or history. Foreign keys use restrictive deletion semantics.
- Historical periods, associations, versions, audit records and disposition metadata are retained according to applicable retention rules.
- Corrections create new versioned/audited records; they do not silently overwrite historical facts.
- Exceptional physical disposition is a controlled legal/retention process and must respect legal hold and retained references.

### 3.4 Temporal and concurrency conventions

- Technical timestamps are UTC. Validity intervals use [ValidFromUtc, ValidUntilUtc); a null end means open-ended.
- A finite end MUST be later than its start. Timestamp precision is normalized before comparisons and persistence.
- Entities subject to concurrent modification carry an integer Version. A write supplies the expected version and increments it atomically.
- Conflicts are returned as conflicts; implementations MUST NOT silently discard changes or retry by overwriting a newer version.
- Audit sequence allocation and the associated aggregate mutation occur in the same local transaction.

## 4. Core catalogue entities

### 4.1 Product

Product identifies a KUKULCAN product.

| Attribute | Rule |
|---|---|
| ProductId | UUID/GUID primary key; permanent and immutable |
| ProductCode | Required canonical code; maximum 64 characters; globally unique in SaaS; editable only while Draft and immutable after publication |
| Name / Description | Required Name and optional Description; editable descriptive attributes |
| State | Draft, Active or Inactive |
| Version | Optimistic concurrency token |

A Product is created in Draft. Draft is a preparation state: it cannot admit contracts, Deployments, associations, activations or product-selector visibility. Publication is an explicit Draft → Active transition. A Product can be published only once and cannot return to Draft. ProductCode may be changed while Draft; publication makes it permanently immutable. Name and Description remain editable after publication, with every change versioned and audited. Active → Inactive and Inactive → Active are explicit audited transitions. An inactive Product cannot admit new contracts, Deployments, associations or activations. Existing history remains. A Product with related records is not physically deleted.

### 4.2 Deployment

Deployment identifies an installation/runtime boundary of one Product.

| Attribute | Rule |
|---|---|
| DeploymentId | UUID/GUID primary key; permanent and immutable |
| ProductId | Required FK to Product |
| DeploymentCode | Required canonical code, maximum 64 characters, unique within Product; editable only while Draft and immutable after publication |
| DeploymentType | Required immutable SaaS or OnPremises from creation |
| State | Draft, Active or Inactive |
| Version | Optimistic concurrency token |

A Deployment is created in Draft. Its ProductId and DeploymentType are immutable from creation; DeploymentCode may be changed only while Draft and becomes permanently immutable at publication. Publication is an explicit Draft → Active transition and is allowed only while the owning Product is Active; Application validates this condition in the same transaction. A Draft Deployment cannot admit Tenant associations or activations. A Deployment can be published only once and cannot return to Draft. Active → Inactive and Inactive → Active are explicit audited transitions; reactivation requires the owning Product to be Active. Each SaaS Product has exactly one SaaS Deployment across all lifecycle states; that Deployment serves multiple Tenants of the Product. An On-Premises Product may have multiple independent Deployments, one per customer installation. For initial On-Premises installation, creation of the Deployment, local Tenant and exclusive association, and publication of the Deployment are committed atomically. DeploymentType determines profile/cardinality rules and cannot be converted. An inactive Deployment cannot admit new associations or activations; its history remains. A Deployment with related records is not physically deleted.

### 4.3 Tenant

Tenant identifies one company/legal or legally recognized business identity in its own catalogue authority.

| Attribute | Rule |
|---|---|
| TenantId | UUID/GUID primary key; permanent, immutable, never reused or transferred |
| Profile | Required immutable catalogue profile: SaaS or OnPremises |
| CreatedAtUtc | Required normalized UTC creation instant |
| Version | Optimistic concurrency token |

- In SaaS, TenantId is unique in the central catalogue. In On-Premises, TenantId is unique only in the local installation authority and independent of all other catalogues.
- Profile identifies the catalogue authority and cannot be changed after creation. SaaS and On-Premises remain physically isolated in separate database/catalogue authorities.
- Tenant has no `State` attribute. SaaS lifecycle state is persisted separately in `SaaSTenantLifecycle`, whose TenantId is its primary key and whose composite (TenantId, Profile) foreign key references the matching Tenant identity/profile with restrictive deletion. Its immutable Profile discriminator is fixed to SaaS and is protected by a database check constraint.
- A SaaSTenantLifecycle row exists only for a SaaS Tenant. Creating a SaaS Tenant aggregate creates its companion lifecycle record atomically; its required State starts as PendingActivation and its Version is an optimistic concurrency token. An On-Premises Tenant aggregate has no lifecycle object, row or State column.
- The only SaaS lifecycle transitions are PendingActivation → Active, PendingActivation → Archived, Active → Suspended, Active → Archived, Suspended → Active and Suspended → Archived. Archived is terminal.
- An On-Premises Tenant has no SaaSTenantLifecycle row and no persisted State column. Local tenant resolution does not depend on the SaaS lifecycle state machine.
- Domain creation of a SaaSTenantLifecycle for an On-Premises Tenant is rejected. Infrastructure maps Tenant and SaaSTenantLifecycle to separate tables and uses restrictive deletion semantics.
- Legal identity and descriptive changes do not change TenantId. Tenant records with relationships or history are not physically deleted.

### 4.4 DeploymentTenant

DeploymentTenant is the operational association between one Deployment and one Tenant. It is separate from the commercial Tenant–Product contract.

| Attribute | Rule |
|---|---|
| DeploymentTenantId | UUID/GUID primary key |
| DeploymentId | Required FK to Deployment |
| ProductId | Required FK to Product; retained as the relational discriminator for composite integrity |
| TenantId | Required FK to Tenant |
| TenantProductContractId | Nullable FK; required for SaaS, null for On-Premises |
| State | Active or Inactive |
| Version | Optimistic concurrency token |

Only an Active Deployment may participate in an active DeploymentTenant association. Draft Deployments cannot receive operational Tenant associations. The pair (DeploymentId, TenantId) is unique in both profiles. ProductId is stored on the association so composite foreign keys can enforce that the referenced Deployment and commercial contract belong to the same Product and catalogue. The association is not physically deleted; state changes and history are audited.

**SaaS rules**

- One Tenant may be associated with multiple Deployments, provided each belongs to a Product contracted by that Tenant.
- A SaaS Deployment may serve multiple Tenants.
- TenantProductContractId is required and must identify a contract for the same Tenant and the Product that owns the Deployment.
- An active association requires the Tenant, Product and Deployment to be Active and the referenced contract to have an effective period. An applicable grace period is effective.
- If the Tenant is suspended/archived, the Product/Deployment becomes inactive, or the contract ceases to be effective, the association cannot remain operationally active. State changes and dependent association updates must be consistent in one local transaction.
- The contract reference is retained when the contract expires or is cancelled. It is checked again before activation/reactivation.

**On-Premises rules**

- Each On-Premises Deployment has exactly one local Tenant.
- A local Tenant association is exclusive to that installation and cannot be shared, replaced, deleted or transferred.
- TenantProductContractId is null; SaaS contracts do not govern local tenant resolution.
- A unique constraint on DeploymentId for On-Premises associations enforces at most one association. Infrastructure ensures that an installed Deployment has exactly one association.
- Deployment inactivity does not remove the protected association.

The physical model must enforce profile-specific uniqueness using provider-equivalent constraints. If conditional uniqueness cannot be expressed portably as a single filtered index, the provider mapping must use an equivalent enforceable representation without changing semantics.

## 5. Commercial contract model

### 5.1 TenantProductContract

TenantProductContract represents a commercial relationship between one Tenant and one Product. It is distinct from the operational DeploymentTenant association.

| Attribute | Rule |
|---|---|
| TenantProductContractId | UUID/GUID primary key |
| TenantId | Required FK to Tenant in same catalogue |
| ProductId | Required FK to Product in same catalogue |
| State | Draft, Active, Suspended, Cancelled or Expired |
| Version | Optimistic concurrency token |

(TenantId, ProductId) is deliberately not unique: successive or historical contracts for the same pair are allowed. A supporting index is required. A contract alone does not make a Tenant selectable; Tenant state and an effective period are also required.

Only an Active contract may admit effective periods. Contract state changes are audited and do not delete or rewrite historical periods. Cancellation, expiry, suspension, renewal or modification preserves historical periods and operational references.

### 5.2 ContractPeriod

ContractPeriod records a distinct contractual period.

| Attribute | Rule |
|---|---|
| ContractPeriodId | UUID/GUID primary key |
| TenantProductContractId | Required FK |
| TenantLocationVersionId | Required FK to the location version applicable to this period |
| TerritorialCalendarVersionId | Nullable FK; required when PeriodType is Grace and null when PeriodType is Ordinary |
| ValidFromUtc / ValidUntilUtc | Semi-open UTC interval; end nullable |
| PeriodType | Ordinary contractual period or grace period |
| PeriodState | Scheduled, Effective, Grace, Expired or Cancelled |
| CreatedAtUtc | UTC creation timestamp |
| Version | Optimistic concurrency token |

Functional contract start/end values remain natural dates in the Tenant's local date context, as specified by the Functional Model. Their relational boundaries are stored as UTC instants: ValidFromUtc is the instant at the beginning of the local start date; ValidUntilUtc is the instant at the beginning of the day after the last valid local date, preserving the semi-open interval. The referenced TenantLocationVersion is mandatory for every period and preserves the applicable location/time-zone context. TerritorialCalendarVersionId is mandatory only when PeriodType is Grace, whose working-day calculation depends on a territorial calendar; it is nullable when PeriodType is Ordinary. When supplied, TerritorialCalendarVersion must be the applicable version referenced by that TenantLocationVersion and must match its jurisdiction and territorial scope. Later location or calendar changes do not reinterpret historical periods. The referenced TenantLocationVersion must belong to the same Tenant as the TenantProductContract. Infrastructure validates these cross-entity references transactionally; a provider may additionally enforce them with composite foreign keys. A period with PeriodType Grace without TerritorialCalendarVersionId is invalid; a period with PeriodType Ordinary must have TerritorialCalendarVersionId null. Periods for the same Tenant–Product pair MUST NOT overlap, including periods attached to different successive or historical TenantProductContract records. This is a pair-wide temporal invariant, not merely a per-contract check. A finite end must be later than the start. A period is not overwritten to represent renewal, extension, cancellation or correction; a new historical record and audit event are created as required.

Approved period states are Scheduled, Effective, Grace, Expired and Cancelled. Grace counts as effective for SaaS selector eligibility. Expired and Cancelled periods cannot authorize a new operational activation. Expiry may be derived from UTC time and validity rules; it does not require bulk state updates. Historical periods are not reactivated or retrospectively changed.

Contract renewal, modification, cancellation and expiry identify affected DeploymentTenant associations. Contract and association changes are performed in one local transaction, with actor/reason/time/evidence recorded. No distributed transaction is assumed.

## 6. Legal identity and location model

### 6.1 TenantLegalIdentity

Legal identifiers are separate from TenantId. A Tenant may have multiple jurisdiction-aware legal identities, including identifiers issued under different jurisdictions or identifier types.

`TenantLegalIdentity` is the stable identity grouping one Tenant, one jurisdiction and one identifier type. It has a UUID/GUID `TenantLegalIdentityId`, required `TenantId`, immutable canonical `JurisdictionCode` and `IdentifierType` (uppercase ASCII letters, digits, dot or underscore; maximum 64 characters each), and an integer optimistic-concurrency `Version`. Its Tenant FK uses restrictive deletion. The jurisdiction and identifier type cannot be changed after creation; a different jurisdiction/type requires a separate identity record. Creation also creates the first version atomically.

The identity has a one-to-many relationship to `TenantLegalIdentityVersion`. The version stores immutable snapshots of JurisdictionCode and IdentifierType, and a composite FK `(TenantLegalIdentityId, JurisdictionCode, IdentifierType)` references the corresponding identity key. This prevents a version from carrying a different jurisdiction/type from its parent. The aggregate resolves its current version by the open-ended validity interval (`ValidUntilUtc IS NULL`) and exposes history ordered by VersionNumber; correctness must not depend on database/navigation materialization order.

The uniqueness rule applies to current versions by `(JurisdictionCode, IdentifierType, NormalizedIdentifier)` within one catalogue. `CurrentNormalizedIdentifier` contains the normalized value only while the version is current; it is null after that version is superseded. A unique index on `(JurisdictionCode, IdentifierType, CurrentNormalizedIdentifier)` therefore protects current assignments while allowing historical versions to retain the same identifier. SQL Server uses a filtered unique index for non-null current values; PostgreSQL and MySQL use their multiple-NULL unique-index semantics. All providers use binary comparison semantics for jurisdiction, identifier type and normalized identifier. Concurrent assignment is protected by the database constraint and transactional conflict handling. SaaS and On-Premises catalogues enforce uniqueness independently.

Suspected duplicates produce an administrative alert/review; they do not trigger automatic merge, deletion or transfer.

### 6.2 TenantLegalIdentityVersion

Each legal identity has monotonically numbered versions. Version payloads are immutable; superseding a current version performs one permitted temporal closure by setting its `ValidUntilUtc` and clearing `CurrentNormalizedIdentifier` exactly once. No original/normalized value, provenance, actor or recording timestamp is overwritten.

- `TenantLegalIdentityVersionId` is a UUID/GUID primary key.
- `TenantLegalIdentityId` is a required FK to the stable identity; `(TenantLegalIdentityId, VersionNumber)` is unique and VersionNumber starts at 1 and increases by one.
- `CurrentVersionIdentityId` is a nullable provider-neutral uniqueness marker: it equals `TenantLegalIdentityId` only for the current version and is null after temporal closure. A unique index on this marker enforces at most one current version per stable identity on SQL Server, PostgreSQL and MySQL.
- `JurisdictionCode` and `IdentifierType` are immutable snapshots matching the parent identity.
- `OriginalIdentifier` preserves the official value; `NormalizedIdentifier` preserves the jurisdiction-normalized comparison value. Each is required and limited to 512 characters.
- `ValidFromUtc` is required; `ValidUntilUtc` is nullable for the current version and, when present, must be later than ValidFromUtc. Intervals use `[ValidFromUtc, ValidUntilUtc)`.
- Versions of the same identity cannot have overlapping validity intervals; at most one version is current.
- `SourceReference` is required (maximum 512 characters) and identifies the official document or authoritative registry source. `EvidenceReference` is an optional opaque reference to supporting evidence (maximum 256 characters); evidence binaries remain in the separate evidence model/storage workflow.
- `RecordedAtUtc` is required UTC. `Actor` is a required immutable ActorReference snapshot storing ActorType, ActorId, ActorSource and optional DisplayReference; it has no FK to an external identity store.
- TenantId remains unchanged when legal identity data changes.

### 6.3 TenantLocation, TenantLocationVersion and TenantLocationVersionPurpose

TenantLocation is the stable identity of one location belonging to a Tenant. It has a UUID/GUID TenantLocationId, required TenantId FK and optimistic-concurrency Version. It does not own a mutable or exclusive LocationType; its identity remains stable when the location's data, Main designation or purposes change. A Tenant may have multiple location identities.

TenantLocationVersion stores immutable temporal snapshots for that stable identity. Each version has a UUID/GUID TenantLocationVersionId, required TenantLocationId and TenantId references, monotonically increasing VersionNumber, required TenantLocationAddress, required IANA TZDB TimeZoneId, nullable TerritorialCalendarVersionId GUID, required IsMain, [ValidFromUtc, ValidUntilUtc) validity, RecordedAtUtc, source/evidence references and an immutable ActorReference snapshot. A new version closes the previous current version at its ValidFromUtc; historical address, time-zone, calendar reference and purpose assignments are retained. The aggregate resolves its current version by the open-ended validity interval and orders history by VersionNumber, independently of navigation materialization order. A calendar reference is validated when the version is created; it is not silently rewritten or re-resolved when reference datasets or calendar publications later change.

TenantLocationAddress is an immutable value object with CountryCode (ISO 3166-1 alpha-2), optional AdministrativeArea, Locality, DependentLocality and PostalCode, required AddressLine1 and optional AddressLine2/AddressLine3. PostalCode is text. TimeZoneId uses IANA TZDB identifiers (for example, Europe/Madrid), not Windows time-zone IDs or fixed UTC offsets. TerritorialCalendarVersionId is a nullable GUID snapshot; its relational FK and jurisdiction/territorial-scope/territory compatibility enforcement will be implemented together with the TerritorialCalendarVersion aggregate, rather than represented by a premature placeholder entity.

The location's purposes are not an exclusive classification. TenantLocationVersionPurpose is a separate relation keyed by (TenantLocationVersionId, Purpose), so one version may simultaneously serve Legal, Fiscal and Operational purposes. Approved purpose values are Legal, Fiscal and Operational. Main is not a purpose value: it is the versioned IsMain designation. Purpose changes are represented by creating a new location version with its own purpose associations; previous associations remain historical.

- At most one current Main location may exist per Tenant. CurrentMainTenantId equals TenantId only on a current version where IsMain is true; it is null otherwise. A unique index enforces this rule.
- At most one current Legal location may exist per Tenant. CurrentLegalTenantId equals TenantId only on a current Legal purpose association; it is null for non-Legal purposes and after temporal closure. A unique index enforces this rule.
- CurrentVersionTenantLocationId equals TenantLocationId only for the current version and is null after closure. A unique index enforces at most one current version per stable location.
- Fiscal and Operational purposes are not unique per Tenant; multiple current locations may have either purpose.
- The Tenant FK, location/version relationship and version/purpose relationship use restrictive deletion. Composite foreign keys preserve the Tenant ownership snapshot across the relationships.
- Validity uses UTC semi-open intervals. A finite end must be later than its start; version starts for one stable location must increase strictly.
- Each version persists its structured address, required IANA TZDB TimeZoneId and optional TerritorialCalendarVersionId GUID. Changes to any of these values create a new TenantLocationVersion; historical versions retain their original snapshots. A newly created location version may be assigned only the latest currently Published version of an Active calendar. The exact version reference is immutable. If that calendar version is later superseded or its calendar deactivated, the existing location snapshot retains its exact reference; it is not automatically migrated or revalidated. Such a retained reference is a historical calendar snapshot even if its TenantLocationVersion remains the current location version. Explicit adoption of a newer calendar version requires creating a new TenantLocationVersion. Historical location snapshots may retain Published or Superseded versions, including versions whose calendar identity is now Inactive.
- Historical operations retain the exact location and calendar version applicable at the time. A missing calendar entry does not imply a holiday or non-working day.

## 7. Territorial calendar model

### 7.1 TerritorialCalendar

TerritorialCalendar is the stable identity of one official or administratively maintained calendar for a defined jurisdiction and territory. It has:

- `TerritorialCalendarId`: permanent UUID/GUID primary key.
- `CalendarCode`: required canonical business code, maximum 64 characters, unique within the catalogue and immutable after the calendar is first published.
- `JurisdictionCode`: required canonical code identifying the legal jurisdiction that establishes or recognizes the calendar. It is not interchangeable with the territorial scope or territory identifier.
- `TerritorialScope`: required closed initial classification: `Country`, `Region`, `Province` or `Municipality`.
- `TerritoryCode`: required canonical identifier of the concrete territory within the jurisdiction and scope. It is not a display name and must not depend on database collation.
- `Name`: required display name; `Description`: optional descriptive text.
- `State`: `Active` or `Inactive`; `Version`: optimistic-concurrency token.

`TerritorialScope` identifies the level of territorial applicability, not the jurisdiction itself. `TerritoryCode` identifies the actual territory at that level. Codes must be canonical, stable, bounded to 64 characters and interpreted together with `JurisdictionCode` and `TerritorialScope`. The initial conventions SHOULD use recognized official identifiers where available (for example ISO 3166-1 alpha-2 for countries and ISO 3166-2 subdivision identifiers for regions/provinces); municipality identifiers use the competent jurisdiction's official municipality code. Where no common external standard exists, the code namespace and issuing authority must be documented in the calendar version's source/provenance. Display names, translations and postal codes are not territory identifiers.

The initial four scope values are deliberately explicit. Adding another territorial level or changing the meaning/encoding of an existing level requires a new approved design decision and a specification revision. Published records must never be silently reinterpreted.

A calendar identity is created in the Inactive state. Its first version may be published while the calendar is Inactive as a one-time initialization exception, solely to make subsequent activation possible. The calendar can be activated only after at least one version has been Published. After that first publication, every further publication requires the calendar to be Active; deactivation blocks new location assignments and publications until explicit, audited reactivation. Deactivation does not invalidate existing references. CalendarCode, JurisdictionCode, TerritorialScope and TerritoryCode identify the calendar's scope and are immutable after its first version is published; changing territorial identity requires a new calendar identity. Name and Description may be updated with optimistic concurrency and audit.

### 7.2 TerritorialCalendarVersion

TerritorialCalendarVersion is an immutable snapshot of the rules and source material applicable to one calendar identity. It has:

- `TerritorialCalendarVersionId`: permanent UUID/GUID primary key.
- `TerritorialCalendarId`: required FK to TerritorialCalendar; composite ownership keys preserve the calendar identity.
- `VersionNumber`: required positive integer, monotonically increasing and unique per calendar.
- `Version`: required integer optimistic-concurrency token for the version aggregate, including its Draft day collection.
- `Status`: `Draft`, `Published` or `Superseded`.
- `PublishedAtUtc`: null while Draft; required when Published or Superseded.
- `RecordedAtUtc`: required UTC instant when the version was recorded.
- `SourceReference`: required bounded reference to the official publication, legal instrument or authoritative source supporting the rules; it is immutable after publication.
- `WorkingWeekMask`: required provider-neutral integer bit mask for the ordinary working days. Bits 0–6 represent ISO weekdays Monday–Sunday respectively; a set bit means working day. Values must be in the range 1–127, so at least one and at most seven distinct weekdays are configured. Domain exposes the corresponding typed weekday set; Infrastructure persists the integer mask consistently across providers. The bit assignment is part of the contract and must not change.

The working week is part of the version, not a global application assumption. A version may define any non-empty combination of one to seven working weekdays; zero working days are invalid, and Monday–Friday is merely one possible configuration. A change to the ordinary working week requires a new version. The published rule content and all working-week values are immutable. The only permitted lifecycle metadata transition is Published to Superseded when a replacement version is published.

A calendar version is created as Draft. Draft versions may be edited and have their day exceptions added, changed or removed. Publication is an explicit transactional transition from Draft to Published and requires a valid non-empty working-week definition, required source provenance and valid day records. A version can be published only once and cannot return to Draft. Publishing a new version makes the previously Published version Superseded in the same transaction; the prior version remains queryable and immutable. A calendar has at most one currently Published version. The first version may be published while its calendar is Inactive only under the one-time initialization exception defined above; subsequent publications require an Active calendar. A new current location-version assignment that includes a calendar must reference the latest Published version while the calendar is Active. Existing location snapshots retain their exact version reference when it later becomes Superseded; no bulk rewrite or automatic adoption occurs. Calendar deactivation prevents new assignments and, after initialization, publications, but does not delete, rewrite or invalidate retained snapshots.

`VersionNumber` is allocated monotonically within the calendar identity and must remain unique under concurrent creation. `Version` is the optimistic-concurrency token for the entire version aggregate: every mutation to its Draft day collection must supply the expected version and atomically increment the parent version. Day rows do not require independent concurrency tokens because all Draft day maintenance is serialized through the parent aggregate. Publication and supersession must be atomic, audited and concurrency-safe. No update to a Published or Superseded version or its child day records is permitted; corrections always create a new Draft version and publish it.

### 7.3 TerritorialCalendarDay

TerritorialCalendarDay represents an explicit date-specific exception or override to the ordinary working-week rule of one calendar version. It has:

- `TerritorialCalendarDayId`: permanent UUID/GUID primary key.
- `TerritorialCalendarVersionId`: required FK to exactly one calendar version.
- `CalendarDate`: required date-only value, without time-zone conversion.
- `DayType`: required classification from the initial closed set: `WorkingDay`, `Weekend`, `PublicHoliday`, `RegionalHoliday`, `LocalHoliday` or `ExceptionalNonWorkingDay`.
- `Description`: optional bounded explanation.
- `SourceReference`: optional bounded provenance reference for the individual date when it differs from or supplements the version-level official source.

A day row overrides the ordinary working-week result for its exact date. `WorkingDay` explicitly makes a date working even when its weekday is not in the version's WorkingWeek. `Weekend` explicitly makes a date non-working and is useful for exceptional closures or explicit classification of a date otherwise in the working week. `PublicHoliday`, `RegionalHoliday`, `LocalHoliday` and `ExceptionalNonWorkingDay` make the date non-working. A date with no row is interpreted solely from the version's WorkingWeek; absence of a row never implies a holiday.

The initial `DayType` set is closed. Adding a category or changing the meaning of an existing category requires an explicit design decision and specification revision. Existing published values are never silently remapped. If two authorities or rules would classify the same date differently, the version must resolve that conflict to one effective DayType for the date; duplicate competing rows are not permitted.

`(TerritorialCalendarVersionId, CalendarDate)` is unique. A version may contain multiple calendar years. Dates are stored as logical calendar dates, not UTC instants. Draft versions permit day-row maintenance; once the parent version is Published, day rows are immutable. A corrected date is represented in a new version, preserving the previous version and its exact interpretation.

### 7.4 Territorial compatibility with TenantLocationVersion

A TenantLocationVersion may optionally reference one exact TerritorialCalendarVersion through `TerritorialCalendarVersionId`. Every newly created TenantLocationVersion is a new current assignment/snapshot, including versions created because the address, time zone, Main designation or purpose associations change. If the new version includes a calendar, it must reference the latest Published version of an Active calendar in the same catalogue. Draft and Superseded versions are never eligible for a new assignment. A prior calendar reference must not be copied forward when it has become Superseded or its calendar is Inactive; the new version must adopt the latest eligible Published version. If no eligible compatible version exists, the reference may be absent only when the use case does not require a calendar. Any operation that calculates grace working days must reject a missing calendar reference. Once stored, the exact reference is an immutable snapshot: later publication or calendar deactivation never rewrites or invalidates it. Older TenantLocationVersion records retain their exact references, including Superseded versions and calendars now Inactive. This is historical preservation, not a new assignment. Explicit adoption of a newer version always creates a new TenantLocationVersion.

Compatibility is evaluated using the complete canonical identity tuple `JurisdictionCode`, `TerritorialScope` and `TerritoryCode`, not by country alone. The location's `CountryCode` must match the resolved country. For `Country`, the calendar TerritoryCode must identify that country. For `Region` and `Province`, the TerritoryCode must identify a subdivision belonging to that country and the location's AdministrativeArea must resolve to that exact subdivision. For `Municipality`, the TerritoryCode must identify a municipality belonging to the jurisdiction and the location's administrative-area/locality components must resolve to that exact municipality. A calendar's scope is not a fallback or inheritance chain; matching only the country is insufficient for a more specific scope.

**Authoritative resolution boundary.** Application owns an `ITerritoryResolver` port. It resolves the structured `TenantLocationAddress` independently of any requested calendar and returns the complete canonical territorial hierarchy established by an authoritative reference catalogue: country, jurisdiction code, and every available Region, Province and Municipality node, including each node's canonical scope/code and exact parent-child relationships. The result also contains the authoritative reference-data source and dataset version. It does not return only one calendar-dependent territorial identity. The resolver must establish exact, unambiguous relationships; display-name fuzzy matching, postal-code inference and database collation are not acceptable substitutes. If required address components are missing, the hierarchy is ambiguous, the authoritative source cannot establish membership, or the source cannot confirm that its returned reference-data version is authoritative for the state being validated, the use case fails closed and the request/assignment is rejected. Freshness is determined by the authoritative source's validity metadata and approved refresh policy; this specification does not impose a universal cache TTL. No best-effort or broader-scope fallback is allowed.

The Application use case passes the complete canonical hierarchy to a Domain policy/value object. Domain selects the node corresponding to the calendar's `TerritorialScope` and compares its canonical `TerritoryCode` together with `JurisdictionCode`; the country relationship must also match. Domain does not call the resolver, access external catalogues or depend on Application/Infrastructure. Infrastructure supplies the adapter for the Application port; its backing authoritative dataset/service and refresh mechanism are technical integration choices and must not alter the canonical contract. Resolver provenance (source and reference-data version) is captured in the assignment audit event so the decision can be reconstructed. The resolver is invoked when a location-change request is submitted and when a calendar is assigned to a new location version. The request/assignment audit preserves the exact complete hierarchy resolution and source version used. Retained historical snapshots are never re-resolved against later reference-data versions.

The calendar reference remains optional for a location when no calendar-dependent operation is required. Absence of a calendar does not imply a default calendar or a particular holiday schedule. Every operation that calculates grace working days requires the exact calendar version assigned to the applicable TenantLocationVersion; without it, the operation is rejected rather than guessing or using a default. ContractPeriod references to TerritorialCalendarVersion must identify the same exact version as the applicable TenantLocationVersion when the contract period requires a calendar. No reference may cross SaaS/On-Premises catalogue boundaries.

### 7.5 Lifecycle, audit and deletion invariants

- Calendar identity and versions are never physically deleted while referenced or historically relevant; all FKs use restrictive deletion.
- Calendar creation, identity activation/deactivation, version creation/publication/supersession and day-rule changes in Draft are audited. Published content is immutable; audit records preserve version IDs and source references.
- CalendarCode is unique within the catalogue. `(TerritorialCalendarId, VersionNumber)` and `(TerritorialCalendarVersionId, CalendarDate)` are unique.
- A calendar has at most one Published version. A version has exactly one calendar identity; a day has exactly one version.
- A new location-version assignment must target the latest Published version of an Active calendar and pass authoritative jurisdiction/scope/territory resolution; existing snapshots retain exact Published/Superseded references after later lifecycle changes.
- Calendar version mutations and all Draft day mutations use the parent TerritorialCalendarVersion.Version token and are committed with their audit sequence in one transaction; each child-day change increments the parent token.
- Calendar version publication, prior-version supersession and current-version uniqueness are atomic under concurrent publishers.
- All three database providers must preserve identical date, uniqueness, FK, immutable-history and concurrency semantics.


## 8. Audit model

### 8.1 AuditEvent

AuditEvent is a common append-only physical table for catalogue and evidence-related audit events.

| Attribute | Meaning |
|---|---|
| AuditEventId | UUID/GUID event identity |
| AggregateType / AggregateId | Logical entity type and UUID identity |
| SequenceNumber | Monotonic sequence within aggregate |
| EventType | Stable event classification |
| OccurredAtUtc | UTC event time |
| ActorType | Required Human, Service or System classification |
| ActorId | Required stable actor identity/reference |
| ActorSource | Required identity-origin/system reference |
| DisplayReference | Optional descriptive snapshot; not an identity key |
| Reason | Reason or justification |
| PreviousValues / NewValues | Validated normalized JSON snapshots/deltas |

(AggregateType, AggregateId, SequenceNumber) is unique. Events are immutable and append-only. Their aggregate reference is polymorphic and therefore has no conventional FK; Infrastructure validates the referenced aggregate and sequence within the same transaction.

Audit covers Product, Deployment, Tenant, contracts, periods, associations, legal identities, locations, calendars, requests, evidence, evidence versions, retention policies, exceptions, evaluations, disposal authorization/execution, storage operations, locations, migrations and replicas. It includes creation, transitions, approvals/rejections, reference changes, retention/legal-hold/disposition and relevant operational outcomes.

Audit records preserve entity and version references, actor/source, UTC time, sequence, reason and relevant references. They MUST NOT duplicate evidence binaries or retain unnecessary personal data.

### 8.2 Historical JSON

PreviousValues and NewValues contain valid, normalized JSON. UUIDs use canonical representation and timestamps use ISO 8601 UTC. Serialization and validation are performed above the persistence adapter; the database stores the resulting provider-neutral JSON representation. Provider mappings must preserve equivalent validation and retrieval semantics.

### 8.3 ActorReference

Audit, request and evidence workflows persist ActorReference as a value object composed of ActorType (Human, Service or System), ActorId, ActorSource and optional DisplayReference. Each owning record stores all four components; DisplayReference may be null. In AuditEvent these are explicit columns. In records containing named actor roles, such as RequestedBy and ResolvedBy, each role persists its own component set (for example, RequestedByActorType, RequestedByActorId, RequestedByActorSource and nullable RequestedByDisplayReference). The same rule applies to evidence upload/review actors and lifecycle/disposal transitions.

Every persisted ActorReference is an immutable snapshot of the actor identity and origin at the time it is recorded. Later changes in HostAuth or another identity source do not rewrite historical values. ActorReference is not a user entity or a foreign key to an external identity store; no credentials, user table or external identity FK is introduced. Tenants does not store authentication credentials or become a user/identity provider. Human identity is supplied through the approved HostAuth integration. Service and System actors remain distinguishable.

## 9. Registration requests and evidence

### 9.1 TenantRequest

TenantRequest represents registration or administrative work.

- UUID/GUID TenantRequestId.
- Nullable TenantId for initial registration; required once linked to an existing Tenant.
- RegistrationReference FK, required for an initial registration request and null for requests opened against an existing Tenant.
- RequestType, RequestStatus, submitted/resolved UTC dates.
- RequestedBy and ResolvedBy ActorReferences, reason and resolution reason.
- Optimistic Version.
- Complete immutable history through audit.

An initial request exists before a Tenant is created. At most one open request of the same type may exist for a Tenant. Open states are Draft, Submitted, UnderReview and PendingInformation; terminal states are Approved, Rejected and Cancelled.

For initial registration where TenantId is null, RegistrationReference supplies the stable correlation identity and enforces at most one active initial request for that reference. A provider-equivalent conditional uniqueness mechanism is required. When the request is approved, the resulting Tenant is created and linked to the same RegistrationReference in the approval transaction; the reference remains immutable as the permanent provenance of that registration.

Allowed transitions:

| Current state | Allowed next state |
|---|---|
| Draft | Submitted, Cancelled |
| Submitted | UnderReview, Cancelled |
| UnderReview | PendingInformation, Approved, Rejected, Cancelled |
| PendingInformation | Submitted, Cancelled |
| Approved, Rejected, Cancelled | No transition; terminal |

A resubmission after a terminal outcome creates a new request ID. Each transition records actor, UTC time and reason. Approval and resulting catalogue mutation occur in the same local transaction. Optimistic concurrency prevents stale approval.

### 9.2 RegistrationReference

RegistrationReference is a logical relational entity in the applicable catalogue/profile representing one initial registration process.

| Attribute | Rule |
|---|---|
| RegistrationReference | UUID/GUID primary key; permanent and immutable |
| TenantId | Nullable FK to Tenant; populated only when the initial request is approved and the Tenant is created; immutable once assigned |

The initial TenantRequest has a required FK to RegistrationReference. EvidenceStorageOperation records created for that initial request also reference the same RegistrationReference. On approval, RegistrationReference.TenantId, TenantRequest.TenantId and the TenantId of every related EvidenceStorageOperation are set to the newly created TenantId in the same local transaction. The reference remains stable for the process lifetime and is retained on related storage operations as provenance. It is not a substitute for Tenant identity. Its uniqueness scope is the relevant catalogue/profile. A candidate key on (RegistrationReference, TenantId) supports provider-neutral composite integrity where applicable. Infrastructure also verifies transactionally that the request's TenantId, when populated, equals RegistrationReference.TenantId.

### 9.3 TenantRequestTarget

TenantRequestTarget allows one request to affect multiple entities: UUID/GUID TenantRequestTargetId, FK to TenantRequest, TargetEntityType and TargetEntityId (polymorphic reference), OperationType, PreviousVersion and ResultingVersion.

The target reference is validated transactionally by Infrastructure. Approval rejects stale target versions; the request does not overwrite a newer entity state.

### 9.4 TenantEvidence and TenantEvidenceVersion

Evidence metadata is relational; binary content is held outside the relational database.

TenantEvidence has UUID/GUID TenantEvidenceId, FK to TenantRequest and evidence classification. TenantEvidenceVersion has UUID/GUID TenantEvidenceVersionId, parent evidence FK, version number, FileReference, original filename, media type, size, ContentHash, upload timestamp/actor, review metadata, applicable EvidenceRetentionPolicyVersion reference and nullable PrimaryStorageLocationId FK to EvidenceStorageLocation. PrimaryStorageLocationId remains null while no verified primary copy exists; it becomes mandatory when the evidence version is made available. The referenced location must have StoragePurpose Primary and belong to the same catalogue. This FK identifies the current primary location; historical source/target locations remain recorded by EvidenceStorageMigration.

- Evidence identity and binary version are distinct.
- New content creates a new immutable version; prior versions are never overwritten.
- A request references the exact evidence versions submitted/reviewed.
- FileReference is a logical object reference, not a physical provider path or credential.
- Each version has an independent file reference and content hash.
- Binary content is not stored in the relational database.
- Retention, privacy, legal hold and disposition apply to each version.
- Evidence may be submitted and stored while its initial registration request has no TenantId. Its ownership at that stage is established by the TenantRequest and its RegistrationReference, not by a provisional or fabricated TenantId.

Review status is separate from preservation status and functional validity:
- Review: PendingReview, Accepted, Rejected.
- Preservation: Retained, UnderLegalHold, PendingDisposal, Disposed.
- Functional validity is tracked independently and is not inferred from review or preservation status.

Legal Hold blocks disposition. PendingDisposal requires retention eligibility and absence of blockers. Disposed preserves metadata, hash and traceability even if the binary no longer exists. Every status change is audited.

### 9.5 Initial-registration evidence ownership

Evidence and its external-storage operations may be created before the initial Tenant exists. During this phase, TenantRequest/RegistrationReference is the authoritative ownership context; TenantId MUST remain null and MUST NOT be fabricated. EvidenceStorageOperation retains a required reference to the exact TenantEvidenceVersion and a RegistrationReference identifying the initial registration.

Approval performs one local relational transaction that creates the Tenant, links TenantRequest and RegistrationReference to the resulting TenantId, assigns that TenantId to every related EvidenceStorageOperation, increments affected optimistic versions and records the audit events. The RegistrationReference remains on those operations unchanged as provenance. The assignment is one-way: once TenantId is populated it cannot be cleared, changed or transferred.

If approval fails, none of the Tenant creation, request linkage or operation ownership assignments is committed. If an external storage action is pending, running or failed at approval time, its durable operation record remains recoverable; the worker resolves the current ownership context before its next external side effect. Approval does not falsely mark an external storage action as completed.

A rejected or cancelled initial request does not delete its evidence or storage-operation history. Retention, Legal Hold, authorization and disposal rules continue to govern the binary objects and their relational metadata. Before Tenant creation, access is isolated by RegistrationReference and the exact request/evidence chain; after creation, the same records are additionally bound to the resulting TenantId. A shared physical storage location MUST NOT permit cross-registration or cross-Tenant access.

## 10. Evidence retention and controlled disposition

### 10.1 EvidenceRetentionPolicy

Evidence retention policy identity and policy versions are separate relational records.

**EvidenceRetentionPolicy** is the stable logical identity:
- EvidenceRetentionPolicyId: UUID/GUID primary key.
- PolicyCode: required canonical code, maximum 64 characters, unique within the catalogue; immutable after publication.
- The identity record is retained while versions or historical references exist and is not physically deleted.

**EvidenceRetentionPolicyVersion** is an immutable rule set:
- EvidenceRetentionPolicyVersionId: UUID/GUID primary key.
- EvidenceRetentionPolicyId: required FK to EvidenceRetentionPolicy.
- PolicyVersionNumber: required monotonically increasing version number, unique within the policy.
- EvidenceType, RetentionDuration and RetentionTrigger.
- Scope definition: catalogue, jurisdiction, EvidenceType and, where justified, Tenant-specific scope.
- EffectiveFromUtc and nullable EffectiveUntilUtc.
- Status: Active or Inactive, with version state and effective interval retained historically.

A change to any rule, scope, evidence type, retention trigger/duration or effective validity creates a new EvidenceRetentionPolicyVersion; a published version is never overwritten. The policy identity and PolicyCode remain stable across versions. A version must belong to exactly one policy and its validity must be coherent and non-overlapping with other applicable versions of that same policy.

The most specific compatible policy applies. Conflicting mandatory policies block disposition. Each evidence version and each retention evaluation preserves references to the exact EvidenceRetentionPolicyVersion records used. Policy changes do not apply retroactively. Exceptions require explicit approval, reason, actor, validity and audit. No policy or exception can override a Legal Hold.

### 10.2 EvidenceRetentionException

EvidenceRetentionException has UUID/GUID, a required FK to the exact EvidenceRetentionPolicyVersionId and a required FK to TenantEvidenceVersion, and contains Type ExtendRetention or ShortenRetention, Reason, UTC validity interval, approver, creation timestamp and optimistic Version. It never references only the mutable policy identity.

It does not modify the policy. Approval is explicit and audited. ShortenRetention cannot evade mandatory legal retention or Legal Hold. Expired exceptions remain historical records.

### 10.3 EvidenceRetentionEvaluation

EvidenceRetentionEvaluation is an immutable record with UUID/GUID, evidence-version FK, evaluation UTC timestamp, status, optional EligibleForDisposalAtUtc, exact EvidenceRetentionPolicyVersion references and exact versioned exception references, normalized evaluation details and ActorReference. Policy-version references identify the immutable rule sets actually evaluated, not merely their stable policy identities.

Statuses: Eligible, BlockedByLegalHold, BlockedByPolicyConflict, NotYetEligible.

Evaluation order:
1. Legal Hold blocks disposition.
2. Resolve all mandatory applicable policies.
3. Any policy conflict blocks disposition.
4. Evaluate approved, applicable and currently valid exceptions.
5. Calculate eligibility using the most restrictive mandatory retention requirement.
6. Record the outcome and exact versioned references.

Evaluation is reproducible and never overwritten. Recalculation creates a new auditable evaluation. Disposition requires fresh validation before execution.

### 10.4 EvidenceDisposalAuthorization

EvidenceDisposalAuthorization has UUID/GUID, FK to TenantEvidenceVersion and the EvidenceRetentionEvaluation used, status, request/approval dates and actors, reason and optimistic Version. It exposes candidate key (EvidenceDisposalAuthorizationId, TenantEvidenceVersionId) for target-level same-version integrity. At most one authorization per TenantEvidenceVersion may be in Pending or Approved state; a provider-equivalent conditional uniqueness mechanism and transactional concurrency control prevent concurrent active authorizations. One authorization covers every physical copy of that exact evidence version that exists in any known storage location, including the current primary, replicas, archive copies and historical source copies retained after migrations. It is not limited to the current PrimaryStorageLocationId or current EvidenceStorageReplica rows.

Statuses: Pending, Approved, Rejected, Executed, Revoked.

- Creation requires an Eligible evaluation.
- The approver must be authorized and different from the requester.
- Creating the request immediately blocks new Upload/copy, replica-creation and migration operations for the evidence version. The block remains until the authorization reaches Rejected, Executed or Revoked.
- Before approval, all already pending, in-progress or otherwise unresolved operations capable of creating or moving a physical copy must be completed or reconciled. The complete inventory must then be reconciled and closed before approval.
- Before execution, revalidate Legal Hold, mandatory policies, exceptions and referenced versions.
- If reconciliation discovers an omitted physical copy, append a new target without changing or deleting existing targets, suspend further disposal execution, and reconcile the inventory again before resuming.
- Revoked, rejected or executed authorizations cannot be reused.
- Authorization does not itself delete binary content.
- All transitions are audited.

### 10.5 EvidenceDisposalTarget

EvidenceDisposalTarget is an immutable inventory entry identifying one exact physical copy covered by an authorization. It has UUID/GUID EvidenceDisposalTargetId, required FKs to EvidenceDisposalAuthorization, TenantEvidenceVersion and EvidenceStorageLocation, an opaque StorageObjectReference snapshot identifying the exact object within that location, ContentHash, status and creation/audit metadata. The target's evidence version must equal the authorization's evidence version, enforced by a candidate key on (EvidenceDisposalAuthorizationId, TenantEvidenceVersionId) and a composite foreign key from the target. The location and object reference together identify the physical copy; ContentHash validates its content but is not a substitute for copy identity. StorageObjectReference contains no credentials or secrets and is preserved unchanged for historical traceability.

A target is unique within its authorization by (EvidenceDisposalAuthorizationId, EvidenceStorageLocationId, StorageObjectReference). The identity and captured-copy fields of existing targets are never updated or deleted. The target lifecycle status may advance through its defined, audited states; this does not alter the captured inventory identity. Reconciliation may append targets for physical copies discovered later; it must not rewrite the inventory history. Targets cover all known extant copies, including copies at retired locations and historical migration source locations that still contain the object. A target records its disposal progress as Pending, InProgress, Succeeded, Failed or RequiresReconciliation.

The inventory is considered closed for approval only after all known storage locations and all operations capable of creating/moving copies have been reconciled. A later discovery reopens reconciliation and suspends further execution until the appended target is accounted for. Verification of an existing copy may be used for reconciliation, provided it does not create or move a physical copy.

### 10.6 EvidenceDisposalExecution

EvidenceDisposalExecution has UUID/GUID, required FKs to exactly one EvidenceDisposalTarget, its TenantEvidenceVersion and the exact EvidenceStorageOperation that performs the external disposal, status Pending/Succeeded/Failed, UTC timestamps, storage/execution references, failure reason and content hash. Each target has at most one execution identity; each execution references exactly one target. The execution, target and operation must all identify the same TenantEvidenceVersion and EvidenceStorageLocation. The operation type must be Dispose. Composite candidate keys/FKs or equivalent enforceable provider mappings guarantee the evidence-version, location and operation-type matches. EvidenceDisposalAuthorization exposes candidate key (EvidenceDisposalAuthorizationId, TenantEvidenceVersionId), and EvidenceDisposalTarget references it through a composite FK. EvidenceDisposalTarget exposes candidate key (EvidenceDisposalTargetId, TenantEvidenceVersionId, EvidenceStorageLocationId); EvidenceStorageOperation exposes a corresponding candidate key (EvidenceStorageOperationId, EvidenceDisposalTargetId, TenantEvidenceVersionId, EvidenceStorageLocationId, OperationType), allowing the execution relationship to enforce the complete chain. EvidenceStorageOperationId and EvidenceDisposalTargetId are each unique in EvidenceDisposalExecution. Infrastructure validates the exact object reference, ownership context and destination before the external side effect.

- One authorization may have multiple targets and therefore multiple executions, one per physical copy.
- A target's retries reuse its same execution and durable Dispose operation identities idempotently; they do not create duplicate executions.
- Successful execution marks only its target as Succeeded and records that exact copy as disposed.
- The authorization becomes Executed only when every target in its reconciled inventory has a successful execution.
- Partial failures preserve successful executions and their history; failed or unresolved targets prevent authorization completion.
- If the external object is deleted but the relational update fails, reconciliation completes the relational state without deleting the object again.
- Execution affects only the referenced physical copy and evidence version; it does not dispose other versions or copies implicitly.
- Every target and execution transition is audited.

## 11. External evidence storage

### 11.1 EvidenceStorageLocation

EvidenceStorageLocation identifies a logical storage destination: UUID/GUID identifier, immutable-after-first-use StorageProviderCode, StorageLocationCode unique within catalogue, StoragePurpose Primary/Replica/Archive, status Active/Inactive/Retired, CreatedAtUtc, optimistic Version and ConfigurationReference without secrets. A TenantEvidenceVersion's PrimaryStorageLocationId, when populated, must reference a same-catalogue location whose StoragePurpose is Primary. It is nullable only before a verified primary copy exists; once the evidence version is available, the FK is required. Infrastructure validates the purpose, catalogue scope and eligible location status transactionally.

Inactive locations do not accept new operations except authorized recovery. Retired locations retain history and receive no new operations. Provider SDK details, credentials and secrets are not stored in the relational database.

### 11.2 EvidenceStorageOperation

EvidenceStorageOperation is a durable record of asynchronous external storage work with the following logical attributes:

- UUID/GUID EvidenceStorageOperationId.
- Required FK to TenantEvidenceVersion.
- Nullable FK TenantId. TenantId is null only while an initial registration has not yet produced a Tenant; it is required for operations belonging to an already-existing Tenant request.
- Nullable FK RegistrationReference. It is required for operations created for an initial registration and remains unchanged after Tenant assignment as permanent registration provenance. It is null for operations that belong to requests for an already-existing Tenant. When both RegistrationReference and TenantId are populated, the TenantId must equal RegistrationReference.TenantId.
- OperationType Upload/Verify/Dispose.
- Status Pending/InProgress/Succeeded/Failed/RequiresReconciliation.
- IdempotencyKey unique within the catalogue.
- UTC dates, AttemptCount, LastError and optimistic Version.
- Required FK EvidenceStorageLocationId identifying the exact logical destination in the same catalogue.
- Nullable FK EvidenceDisposalTargetId, required if and only if OperationType is Dispose; it identifies the exact inventoried physical copy being disposed. Upload and Verify operations must leave it null. A composite candidate key/FK or equivalent provider constraint guarantees that the target and operation share the same TenantEvidenceVersionId and EvidenceStorageLocationId. EvidenceDisposalTargetId is conditionally unique among Dispose operations so one target cannot be disposed by multiple durable operations; SQL Server filtered indexes, PostgreSQL partial indexes and the MySQL equivalent must preserve the same semantics without restricting multiple null values on non-Dispose operations.
- StorageProviderCode and StorageLocationCode as immutable operation-time snapshots of the referenced location, retained for historical traceability even if the location is later renamed or retired.

An operation always belongs to one evidence version and has an authoritative ownership context. Before the initial Tenant is created, RegistrationReference identifies that context and TenantId is null. For an existing-Tenant request, TenantId is required and RegistrationReference is null. When an initial request is approved, TenantId is assigned to all of its evidence storage operations in the same local transaction that creates the Tenant and links the request/RegistrationReference to it. RegistrationReference is retained and immutable; TenantId is immutable once assigned. No operation may be reassigned to another registration or Tenant.

The TenantRequest reached through TenantEvidence and TenantEvidenceVersion is the source of truth for ownership during initial registration. Infrastructure MUST validate transactionally that the operation's evidence version belongs to the request identified by its RegistrationReference and, after assignment, that the operation TenantId equals the TenantId linked to that same request. The direct references are integrity/correlation aids, not independent authority. Provider mappings MUST enforce the strongest equivalent candidate/composite foreign keys available and retain transactional validation for the cross-entity chain. A row with neither TenantId nor RegistrationReference is invalid. A row with TenantId null and no RegistrationReference is invalid. A RegistrationReference on an operation may coexist with TenantId only after the same registration has been approved and linked to that Tenant; the pair must match RegistrationReference.TenantId. The operation's RegistrationReference FK and TenantId FK, together with transactional validation against the request/evidence chain, prevent reassignment across registrations or Tenants. While RegistrationReference.TenantId is null, an operation carrying that reference must also have TenantId null; once RegistrationReference.TenantId is populated, related operations must carry the same TenantId.

Before Tenant creation, storage access and isolation are scoped to the RegistrationReference and the associated request/evidence version; a shared physical bucket/container does not weaken this logical boundary. After assignment, storage access is validated against the resulting Tenant and the immutable registration provenance. Every read/write/dispose validates evidence-version ownership and the applicable registration/Tenant scope. Historical operations retain their original location after storage migration.

The relational operation record is committed with the corresponding relational state change. A separate process executes and recovers external work. External storage calls MUST NOT execute inside an open relational transaction. Workers MUST resolve and revalidate the current ownership context before performing an external side effect and must not rely on stale Tenant/registration context. Retries are controlled and idempotent; permanent failures require intervention/reconciliation. The creation of an operation is distinct from execution of the external storage action.

### 11.3 EvidenceStorageMigration

EvidenceStorageMigration has UUID/GUID, FK to TenantEvidenceVersion, source and target EvidenceStorageLocation references, required CopyEvidenceStorageOperationId and VerificationEvidenceStorageOperationId references, status, UTC timestamps, source/target content hashes, requester and optimistic Version.

Statuses: Pending, Copying, Verifying, Completed, Failed, RequiresReconciliation.

- Source and target must differ and belong to the same catalogue.
- CopyEvidenceStorageOperationId is a required FK to an EvidenceStorageOperation of type Upload; VerificationEvidenceStorageOperationId is a required FK to an EvidenceStorageOperation of type Verify.
- Both referenced operations must belong to the exact TenantEvidenceVersion referenced by the migration and must target its TargetStorageLocationId. Composite candidate keys/FKs or equivalent provider constraints enforce the evidence-version, target-location and operation-type match.
- The copy and verification references identify the durable operations that execute this migration; their IdempotencyKey and operation history remain authoritative for retries and recovery.
- Logical evidence identity and expected content remain unchanged.
- Source and target hashes are compared before completion.
- TenantEvidenceVersion.PrimaryStorageLocationId is not changed when migration starts or while copying/verifying.
- Only after successful target verification, one local transaction updates PrimaryStorageLocationId to the target, records the completed migration and audit event, and increments the evidence-version optimistic Version.
- The prior primary location remains historical source information in EvidenceStorageMigration; source content is not automatically deleted.
- A target used as the new primary must have StoragePurpose Primary and be eligible for new primary writes.
- Operations are idempotent, recoverable and audited.
- Original and current locations may differ; history preserves both.

### 11.4 EvidenceStorageReplica

EvidenceStorageReplica references one TenantEvidenceVersion and one EvidenceStorageLocation and stores required CopyEvidenceStorageOperationId and VerificationEvidenceStorageOperationId foreign keys, replica state, verified hash, UTC timestamps and optimistic concurrency. The copy reference must identify the exact EvidenceStorageOperation of type Upload that writes this evidence version to the replica location; the verification reference must identify the exact operation of type Verify for the same evidence version and location. Both operation references are mandatory and individually unique across replica records so an operation cannot be reused to justify a different replica. Composite candidate keys/foreign keys or equivalent provider constraints enforce matching TenantEvidenceVersionId, EvidenceStorageLocationId and OperationType for each reference.

Each evidence version has at most one current primary, represented by TenantEvidenceVersion.PrimaryStorageLocationId, and zero or more replicas in locations whose purpose is Replica. Once the version is available, exactly one primary FK is required. A replica must have the same ContentHash as the version and must not reference the same EvidenceStorageLocation as the current primary for that version; (TenantEvidenceVersionId, EvidenceStorageLocationId) is unique among replicas. A replica does not automatically become primary. Promotion is an explicit operation: it verifies the content hash, validates that the target location is eligible for StoragePurpose Primary, updates PrimaryStorageLocationId transactionally, and audits the change. Reads may use only verified Available replicas under operational policy. Disposal remains subject to retention and Legal Hold.

Replica states: Pending, Copying, Verifying, Available, Unavailable, Corrupted, PendingDisposal and Disposed.

Only Available replicas are eligible for reads. Unavailable and Corrupted replicas are excluded. Hash mismatch is audited and alerted. Recovery from corruption requires a fresh copy and verification; the expected content hash is never changed to match corrupted content. State changes are transactional and use optimistic concurrency. Replica availability does not replace primary integrity verification.

## 12. Relational integrity and uniqueness catalogue

The following constraints are mandatory logical invariants. Provider-specific implementation may use different physical mechanisms only where resulting semantics are equivalent and testable.

| Entity / relationship | Required constraint |
|---|---|
| Product | PK ProductId; unique ProductCode within SaaS catalogue |
| Tenant | PK TenantId; required immutable Profile; CreatedAtUtc; Version concurrency token; no State column |
| SaaSTenantLifecycle | PK TenantId; composite FK (TenantId, Profile) to Tenant; Profile fixed to SaaS by check constraint; required State and Version; no On-Premises lifecycle row |
| Deployment | PK DeploymentId; FK Product; unique (ProductId, DeploymentCode); candidate key (DeploymentId, ProductId); exactly one SaaS Deployment per Product across lifecycle states, enforced by the SaaSDeploymentReservation mechanism in the current Infrastructure implementation |
| DeploymentTenant | PK DeploymentTenantId; FKs Deployment, Product and Tenant; unique (DeploymentId, TenantId) |
| On-Premises DeploymentTenant | At most one association per On-Premises Deployment; protected association cannot be deleted/replaced |
| SaaS DeploymentTenant | Required contract reference; composite integrity guarantees same Tenant and Product as Deployment |
| TenantProductContract | PK; FKs Tenant and Product; candidate key (TenantProductContractId, TenantId, ProductId); no unique (TenantId, ProductId) |
| ContractPeriod | PK; required FKs to contract and applicable TenantLocationVersion; nullable FK to TerritorialCalendarVersion, required when PeriodType is Grace and null when PeriodType is Ordinary; when present, calendar version matches the location version; no overlapping periods across all contracts for the same Tenant/Product pair; end null or greater than start |
| TenantLegalIdentity | PK TenantLegalIdentityId; FK Tenant; immutable JurisdictionCode/IdentifierType; Version concurrency token; alternate key (TenantLegalIdentityId, JurisdictionCode, IdentifierType) |
| TenantLegalIdentityVersion | PK TenantLegalIdentityVersionId; composite FK to matching identity/jurisdiction/type; unique (TenantLegalIdentityId, VersionNumber); no overlapping validity; unique nullable CurrentVersionIdentityId marker enforces at most one current version; unique current identifier by (JurisdictionCode, IdentifierType, CurrentNormalizedIdentifier) |
| TenantLocation | PK TenantLocationId; FK Tenant; lookup index (TenantId) |
| TenantLocationVersion | FK TenantLocation; unique (TenantLocationId, VersionNumber); unique nullable CurrentVersionTenantLocationId; unique nullable CurrentMainTenantId; lookup index (TenantId, ValidFromUtc); at most one current Main and one current Legal location per Tenant |
| TenantLocationVersionPurpose | PK (TenantLocationVersionId, Purpose); restrictive FK to exact version; unique nullable CurrentLegalTenantId; no LocationType classification |
| TerritorialCalendar | PK; unique CalendarCode within catalogue; required JurisdictionCode, TerritorialScope and TerritoryCode; scope and territory identity immutable after first publication |
| TerritorialCalendarVersion | FK calendar; unique (TerritorialCalendarId, VersionNumber); Version concurrency token controls Draft day collection; WorkingWeekMask in range 1–127; at most one Published version per calendar; Published/Superseded content immutable |
| TerritorialCalendarDay | FK calendar version; unique (TerritorialCalendarVersionId, CalendarDate); DayType constrained to the six approved values; rows mutable only while parent version is Draft and every mutation increments parent Version |
| TenantLocationVersion calendar reference | Nullable FK/index to exact TerritorialCalendarVersion; new assignments require latest Published version of an Active calendar; existing references remain immutable historical snapshots after supersession/deactivation; same-catalogue and resolver-backed jurisdiction/scope/territory compatibility validated at assignment; FK and lookup index are pending until the calendar aggregate is implemented |

| AuditEvent | Unique (AggregateType, AggregateId, SequenceNumber) |
| RegistrationReference | PK; nullable TenantId FK populated once on approval; immutable reference; candidate key (RegistrationReference, TenantId) |
| TenantRequest | FK RegistrationReference for initial requests; at most one open (TenantId, RequestType); initial request uniqueness by RegistrationReference; approval links the same reference to the resulting Tenant atomically |
| TenantRequestTarget | FK request; polymorphic target validated transactionally |
| TenantEvidenceVersion | FK evidence; unique version number per evidence; independent FileReference; may exist before initial Tenant creation; nullable PrimaryStorageLocationId FK only until a verified primary copy exists, required once available; referenced location must be same-catalogue Primary |
| EvidenceRetentionPolicy | Unique PolicyCode within catalogue; stable identity retained while versions or history exist |
| EvidenceRetentionPolicyVersion | FK to policy; unique (EvidenceRetentionPolicyId, PolicyVersionNumber); immutable published rules; coherent non-overlapping version validity |
| EvidenceRetentionException | Required FKs to exact EvidenceRetentionPolicyVersion and evidence version; approved validity and audit constraints |
| EvidenceRetentionEvaluation | FK evidence version and exact policy-version/exception references; immutable evaluation history |
| EvidenceDisposalAuthorization | FKs evidence version and evaluation; candidate key (EvidenceDisposalAuthorizationId, TenantEvidenceVersionId); separation of requester/approver; at most one Pending/Approved authorization per evidence version; blocks new copy/migration operations until Rejected, Executed or Revoked |
| EvidenceDisposalTarget | Composite FK (EvidenceDisposalAuthorizationId, TenantEvidenceVersionId) to authorization; required FK to exact storage location; candidate key (EvidenceDisposalTargetId, TenantEvidenceVersionId, EvidenceStorageLocationId); unique (AuthorizationId, EvidenceStorageLocationId, StorageObjectReference); immutable append-only inventory; target evidence version equals authorization evidence version |
| EvidenceDisposalExecution | Required unique FKs to one target and its exact Dispose operation; composite integrity guarantees target, execution and operation share evidence version and location; at most one execution identity per target |
| EvidenceStorageLocation | Unique StorageLocationCode within catalogue |
| EvidenceStorageOperation | Composite unique keys (EvidenceStorageOperationId, TenantEvidenceVersionId, EvidenceStorageLocationId, OperationType) and (EvidenceStorageOperationId, EvidenceDisposalTargetId, TenantEvidenceVersionId, EvidenceStorageLocationId, OperationType) for exact operation linkage; conditional unique EvidenceDisposalTargetId for Dispose operations only; Dispose requires EvidenceDisposalTargetId and non-Dispose operations require null; FKs to evidence version and EvidenceStorageLocation in the same catalogue; StorageProviderCode and StorageLocationCode are immutable operation-time snapshots; nullable TenantId only for initial registration; required RegistrationReference for initial-registration operations; when both references exist, TenantId must match RegistrationReference.TenantId; unique IdempotencyKey; request/evidence/Tenant ownership validated transactionally |
| EvidenceStorageMigration | FKs to evidence version/source/target and exact Upload/copy plus Verify operations; composite integrity guarantees both operations belong to the same evidence version and target location; source differs from target and all references remain in same catalogue |
| EvidenceStorageReplica | FKs to evidence version/location and exact Upload/copy plus Verify operations; both operations must target the same evidence version and replica location with their required operation types; each operation reference is unique; unique (TenantEvidenceVersionId, EvidenceStorageLocationId); replicas only in Replica locations; a replica location must differ from the current PrimaryStorageLocationId |

Composite foreign keys or equivalent relational constraints MUST enforce Tenant/Product/Deployment/contract consistency for SaaS associations. DeploymentTenant stores ProductId and references a candidate key (DeploymentId, ProductId) on Deployment. Its contract reference resolves through a candidate key (TenantProductContractId, TenantId, ProductId) on TenantProductContract. Thus the association, Deployment and contract must identify the same Tenant and Product. The ProductId discriminator is also checked for On-Premises associations. Polymorphic references (AuditEvent, TenantRequestTarget) cannot use a conventional FK; Infrastructure validates target identity, type, scope and expected version inside the local transaction.

Temporal non-overlap and conditional uniqueness must be concurrency-safe. ContractPeriod non-overlap is evaluated across all contracts for a Tenant/Product pair. A check performed only in application memory is insufficient. If a provider cannot express a rule using the same DDL construct as another provider, the equivalent mechanism must still prevent concurrent invalid writes and be covered by provider integration tests.

## 13. Index requirements

Indexes support approved administrative lookup, relationship filtering, lifecycle and audit access patterns.

| Entity | Logical index |
|---|---|
| Product | Unique ProductCode |
| Deployment | Unique (ProductId, DeploymentCode); lookup (ProductId, State) for lifecycle queries |
| SaaSDeploymentReservation | PK ProductId; unique DeploymentId; restrictive FKs to Product and the exact Deployment/Product pair; preserves the single SaaS Deployment reservation across lifecycle states |
| DeploymentTenant | Unique (DeploymentId, TenantId); lookup (DeploymentId, State, TenantId) as needed |
| Tenant | (Profile, CreatedAtUtc) |
| SaaSTenantLifecycle | State |
| TenantProductContract | (TenantId, ProductId, State) |
| ContractPeriod | (TenantProductContractId, ValidFromUtc) |
| TenantLegalIdentity | (TenantId, JurisdictionCode, IdentifierType) |
| TenantLegalIdentityVersion | Unique (TenantLegalIdentityId, VersionNumber); unique nullable CurrentVersionIdentityId; unique current (JurisdictionCode, IdentifierType, CurrentNormalizedIdentifier), with provider-equivalent NULL/filter semantics |
| TenantLocation | Non-unique lookup index (TenantId) |
| TenantLocationVersion | Unique (TenantLocationId, VersionNumber); unique nullable CurrentVersionTenantLocationId, CurrentMainTenantId; non-unique history lookup (TenantId, ValidFromUtc); FK lookup index (TerritorialCalendarVersionId) |
| TenantLocationVersionPurpose | Primary key (TenantLocationVersionId, Purpose); unique nullable CurrentLegalTenantId; the primary key supports version-to-purpose lookup; no additional reverse-purpose index is specified until an approved query pattern requires it |
| TerritorialCalendar | Unique CalendarCode; lookup by (JurisdictionCode, TerritorialScope, TerritoryCode) |
| TerritorialCalendarVersion | Unique (TerritorialCalendarId, VersionNumber); filtered/conditional uniqueness for one Published version per TerritorialCalendarId |
| TerritorialCalendarDay | Unique (TerritorialCalendarVersionId, CalendarDate); the composite index also supports version-scoped date-range queries, so no duplicate range index is created |
| AuditEvent | Unique (AggregateType, AggregateId, SequenceNumber) |
| RegistrationReference | Unique UUID/GUID PK; (RegistrationReference, TenantId) candidate key for ownership linkage |
| TenantRequest | (TenantId, RequestStatus, RequestType, SubmittedAtUtc) plus open-request uniqueness |
| TenantEvidence | (TenantRequestId, ReviewStatus) |
| TenantEvidenceVersion | Evidence/version lookup, retention/disposition state and PrimaryStorageLocationId |
| EvidenceRetentionPolicy | Unique PolicyCode |
| EvidenceRetentionPolicyVersion | (EvidenceRetentionPolicyId, PolicyVersionNumber) unique; scope, EvidenceType, status and effective interval |
| EvidenceRetentionEvaluation | (TenantEvidenceVersionId, EvaluatedAtUtc) |
| EvidenceStorageOperation | (TenantEvidenceVersionId, Status), (EvidenceStorageLocationId, Status), conditional unique (EvidenceDisposalTargetId) where OperationType is Dispose plus target lookup, (RegistrationReference, Status) for pre-Tenant work where useful, and unique IdempotencyKey |
| EvidenceDisposalAuthorization | Conditional unique active authorization per TenantEvidenceVersionId (Pending/Approved); (TenantEvidenceVersionId, Status) |
| EvidenceDisposalTarget | Unique (EvidenceDisposalAuthorizationId, EvidenceStorageLocationId, StorageObjectReference); (EvidenceDisposalAuthorizationId, Status); (TenantEvidenceVersionId, EvidenceStorageLocationId) |
| EvidenceDisposalExecution | Unique EvidenceDisposalTargetId; unique EvidenceStorageOperationId; (TenantEvidenceVersionId, Status) |
| EvidenceStorageMigration | (TenantEvidenceVersionId, Status); lookups by CopyEvidenceStorageOperationId and VerificationEvidenceStorageOperationId |
| EvidenceStorageReplica | (TenantEvidenceVersionId, State); unique (TenantEvidenceVersionId, EvidenceStorageLocationId); lookups by CopyEvidenceStorageOperationId and VerificationEvidenceStorageOperationId |

Indexes for legal identity and administrative search must support partial legal-name lookup and exact jurisdiction-aware normalized identifier lookup without changing functional search semantics. Avoid redundant indexes and indexes whose value is not supported by a defined query. Indexes do not replace uniqueness constraints or business validation. Equivalent indexes must exist across all supported providers.

## 14. Transaction boundaries and external side effects

- A single catalogue use case applies related relational changes, concurrency checks and audit sequence in one local database transaction.
- Contract state/period changes and affected DeploymentTenant state changes are coordinated in the same local transaction.
- Initial On-Premises installation creates the Deployment, its one local Tenant and the protected association atomically.
- Request approval, Tenant creation, RegistrationReference linkage and assignment of TenantId to all related initial-registration EvidenceStorageOperation records are atomic in one local transaction. The original RegistrationReference is retained on those operations as immutable provenance; the TenantId assignment is audited and uses optimistic concurrency.
- Storage operations are represented by durable relational records. External object-store operations execute outside open relational transactions and are recovered through idempotent processing/reconciliation. A pending disposal authorization blocks new copy/replica-creation/migration operations for its evidence version; unresolved pre-existing copy/migration operations must be completed or reconciled before the disposal inventory is closed and the authorization approved. The inventory is append-only, and newly discovered copies are added as new targets before execution resumes.
- No distributed transaction across relational providers, storage systems or services is assumed.
- A failed external side effect does not silently undo an already committed catalogue fact; it remains visible as pending/failed/reconciliation work.
- Audit events and aggregate mutation commit or roll back together.

## 15. Provider parity

SQL Server, MySQL and PostgreSQL are supported providers. Provider-specific implementation may differ in UUID representation, Unicode storage, JSON storage, timestamp precision, filtered/partial unique indexes, generated columns, check constraints, locking and index syntax. These differences are infrastructure concerns. All Tenants entity tables are placed in schema `Tenants` on SQL Server and PostgreSQL. MySQL treats schema as an alias for database and therefore follows the `KUKULCAN.SharedKernel.i18n` convention: no EF default schema is applied, and the connection string selects the database in which unqualified Tenants tables are created. This physical namespace difference must not change relational semantics.

The same observable semantics are mandatory across providers for UUID identity and FK integrity; canonical code equality and uniqueness independent of collation; composite Tenant/Product/Deployment/contract consistency; profile-specific cardinalities; temporal validity and non-overlap under concurrent writes; conditional open-request and current-identifier uniqueness; optimistic concurrency and audit sequence atomicity; JSON validation and normalized UTC values; idempotency and external storage recovery; and required index-backed lookup behavior.

Provider parity must be demonstrated by integration tests against each supported database engine, including the conditional one-SaaS-Deployment-per-Product rule and Tenant–Product-wide ContractPeriod non-overlap under concurrent writes. A provider limitation is not permission to weaken a business invariant.

## 16. Design-to-implementation boundary

Issue #8 approves the logical relational design; implementation is a separate, incremental phase. The completed Domain increments implement Product and Deployment aggregates, canonical business codes, Draft/Active/Inactive lifecycle transitions, explicit publication, immutable codes after publication and optimistic version increments; Tenant identity with an immutable SaaS/On-Premises profile and the separate SaaS-only lifecycle state machine; stable TenantLegalIdentity aggregates with monotonically versioned identifier history, immutable identity/provenance/actor snapshots and one-time temporal closure; stable TenantLocation aggregates with versioned address, time-zone, calendar-reference and purpose snapshots; immutable TenantSuspension records; and TenantReactivationRequest aggregates with evidence requirements, review decisions, separation of requester/authorizer and guarded execution. Application defines the TenantLegalIdentity and TenantReactivation repository ports and handlers for suspension-record creation, reactivation submission, evidence attachment, review, authorization/rejection and execution. Infrastructure implements EF Core mappings/repositories for Tenant, SaaSTenantLifecycle, TenantSuspension/evidence, TenantReactivationRequest/evidence, TenantLegalIdentity/version and TenantLocation/version/purpose. Composite FKs bind each reactivation request and latest lifecycle suspension to the exact Tenant-owned suspension; a nullable OpenTenantId unique index enforces one open request per Tenant with a SQL Server filtered index and native multiple-NULL semantics on PostgreSQL/MySQL. The persisted execution blocker snapshot records pending critical incidents, legal/administrative blockers, outstanding security verification, unresolved suspension cause and invalid/insufficient evidence. Review requires authoritative cause/evidence verification; execution repeats it and obtains fresh incident/legal/security state inside the serializable unit-of-work transaction. Lifecycle/request changes and audit events commit atomically. TenantLocation has no Application repository/use cases yet. Auth, evidence-verification and eligibility adapters deliberately fail closed until production sources are registered; trusted HTTP endpoints and the broader suspension request/approval workflow remain pending.

The remaining implementation must be decomposed into independently testable increments. Each increment follows **TEST → RED → Source → GREEN → Coverage**. Tests must assert business and relational invariants, not merely exercise mapping code or inflate coverage.

Remaining work includes the other Domain aggregates and invariants; the broader suspension request/approval workflow; production Auth/HostAuth permission, authoritative evidence-verification and incident/legal/security eligibility adapters; trusted HTTP API contracts/endpoints; EF Core mappings/repositories for the rest of the catalogue and evidence model; external storage adapters/workers; provider-specific migrations; and provider parity verification for schema evolution. Product/Deployment, Tenant identity/SaaS lifecycle, TenantLegalIdentity/version, TenantLocation/version/purpose and the reactivation request/evidence persistence increments are implemented. The TenantLegalIdentity repository adapter and TenantReactivation repository adapter are implemented; legal-identity maintenance use cases/endpoints and TenantLocation repository/use cases remain pending. Legal identity mappings and SQL generation have been verified for all three provider models; uniqueness, historical reuse and actor persistence are covered by SQLite tests, and disposable provider integration tests are available. No migrations have been authored or applied. The initial API host composes Application and Infrastructure, but business HTTP endpoints remain pending. Provider-specific migration design and parity conventions remain in Issue #9.
