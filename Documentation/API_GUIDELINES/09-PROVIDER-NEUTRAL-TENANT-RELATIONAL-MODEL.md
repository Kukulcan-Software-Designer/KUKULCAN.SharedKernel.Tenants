# Provider-Neutral Tenant Relational Model

**Document version:** 1.0.20

**Status:** Issue #8 — approved relational design and subsequent clarifications consolidated; Product/Deployment Domain, Application and initial EF Core Infrastructure persistence implemented and validated on SQL Server, MySQL and PostgreSQL; remaining model mappings and provider-specific migrations pending

**Last updated:** 2026-12-23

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

## 1. Purpose, scope and normative status

This document is the authoritative technical specification for GitHub Issue #8, **Design the provider-neutral tenant relational model**. It consolidates the 66 numbered decisions approved for the issue and the subsequent approved clarifications on evidence storage before initial Tenant creation, conditional ContractPeriod calendar references, ActorReference persistence, immutable evidence-retention policy versioning, primary evidence-storage location tracking and explicit relationships between storage migrations and replicas and their exact copy/verification operations. It defines the logical relational model, identifiers, cardinalities, integrity constraints, indexes, temporal rules, profile isolation and persistence behavior required before provider-specific migrations are designed.

This is the authoritative design specification for the full relational model. Implementation is proceeding in independent, test-driven increments. Product and Deployment Domain aggregates implement their Draft/Active/Inactive lifecycle, explicit publication and post-publication code immutability. The Application layer also implements eight commands for creating, publishing, deactivating and reactivating these aggregates, with expected-version checks where applicable, cross-aggregate validation, audit-event drafts and transaction orchestration through ports. Concrete Product/Deployment repository and unit-of-work adapters, durable AuditEvent storage and sequence allocation, EF Core mappings, database-level uniqueness and optimistic concurrency for the implemented aggregates are now implemented and validated against SQL Server, MySQL and PostgreSQL. This does not imply implementation of the remaining entity aggregates, their mappings, external evidence-storage adapters, provider-specific migrations, API endpoints or remaining runtime behavior. MUST, MUST NOT, SHOULD and MAY express requirement strength.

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

- TenantId is a UUID/GUID primary key, permanent, immutable, never reused or transferred.
- In SaaS, TenantId is unique in the central catalogue.
- In On-Premises, TenantId is unique only in the local installation authority and independent of all other catalogues.
- SaaS lifecycle states are PendingActivation, Active, Suspended and Archived. The On-Premises Tenant does not use this central SaaS lifecycle.
- Legal identity and descriptive changes do not change TenantId.
- Tenant records with relationships or history are not physically deleted.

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

Legal identifiers are separate from TenantId. A Tenant may have multiple jurisdiction-aware legal identities.

A TenantLegalIdentity record groups one jurisdiction/type-specific legal identifier for a Tenant. Its immutable TenantLegalIdentityVersion records carry the original and normalized values, provenance and validity interval. The normalized value is used for comparison; the original official value is preserved.

The uniqueness rule applies to current TenantLegalIdentityVersion values by (JurisdictionCode, IdentifierType, NormalizedValue) within one catalogue. The same value may occur in historical versions of the same identity, but it cannot be assigned to two Tenants at the same time in the same catalogue. An identifier becomes available to another Tenant only after its current validity ends. Concurrent assignment must be protected transactionally. SaaS and On-Premises catalogues enforce uniqueness independently.

Suspected duplicates produce an administrative alert/review; they do not trigger automatic merge, deletion or transfer.

### 6.2 TenantLegalIdentityVersion

Each legal identity has immutable versions.

- TenantLegalIdentityVersionId is a UUID/GUID.
- Each version references its TenantLegalIdentity, has a monotonically increasing version number, original and normalized identifier, validity interval, source/evidence, recorded timestamp and actor.
- Prior versions are immutable.
- Versions of the same identity cannot have overlapping validity intervals.
- At most one version is current.
- TenantId remains unchanged when legal identity data changes.

### 6.3 TenantLocation and TenantLocationVersion

TenantLocation identifies a location belonging to one Tenant. It has a UUID/GUID, Tenant FK, LocationType and optimistic concurrency/version metadata. A Tenant may have multiple Legal, Fiscal, Main and Operational locations.

TenantLocationVersion stores each immutable change to structured address data, classification, validity, provenance and applicable calendar reference. It has its own UUID/GUID and monotonically increasing version. Its structured address includes country, region/state, municipality and postal code, together with the other address components required by the jurisdiction. It also preserves the time-zone reference used to interpret Tenant-local natural contract dates. A relevant location change creates a new version; historical versions are not overwritten.

- At most one current Main location and one current Legal location may exist per Tenant. The Legal/Main classifications are explicit and are not inferred from free-text address fields.
- Location versions of the same classification cannot overlap in validity.
- A version may reference a TerritorialCalendarVersionId; when present, that calendar version must be compatible with the location's jurisdiction and territorial scope.
- Historical operations retain the exact location and calendar version applicable at the time.
- A missing calendar entry does not imply a holiday or non-working day.

## 7. Territorial calendar model

### 7.1 TerritorialCalendar

TerritorialCalendar identifies a jurisdictional/territorial calendar: UUID/GUID TerritorialCalendarId, required canonical CalendarCode (maximum 64 characters) unique within the catalogue, JurisdictionCode, explicit TerritorialScope, Name, Description and Active/Inactive status.

A location may reference only a calendar whose jurisdiction and territorial scope are compatible with that location.

### 7.2 TerritorialCalendarVersion

TerritorialCalendarVersion has a UUID/GUID, FK to the calendar, monotonically increasing VersionNumber, PublishedAtUtc, official SourceReference, RecordedAtUtc and status Draft, Published or Superseded. The source reference identifies the official publication/update basis for that immutable version.

Published versions are immutable. Corrections and updates create a new version; they do not retroactively alter prior published content. Each version preserves its official source and publication date. Publication and supersession are transactional.

### 7.3 TerritorialCalendarDay

TerritorialCalendarDay has a UUID/GUID, FK to one calendar version, CalendarDate, DayType, description and source/provenance as applicable.

(TerritorialCalendarVersionId, CalendarDate) is unique. A version may contain multiple years. A calendar update creates a new version and retains previous day definitions. Historical locations and operations retain references to the version applicable at the time.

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
| Deployment | PK DeploymentId; FK Product; unique (ProductId, DeploymentCode); candidate key (DeploymentId, ProductId); exactly one SaaS Deployment per Product (conditional uniqueness by DeploymentType) |
| DeploymentTenant | PK DeploymentTenantId; FKs Deployment, Product and Tenant; unique (DeploymentId, TenantId) |
| On-Premises DeploymentTenant | At most one association per On-Premises Deployment; protected association cannot be deleted/replaced |
| SaaS DeploymentTenant | Required contract reference; composite integrity guarantees same Tenant and Product as Deployment |
| TenantProductContract | PK; FKs Tenant and Product; candidate key (TenantProductContractId, TenantId, ProductId); no unique (TenantId, ProductId) |
| ContractPeriod | PK; required FKs to contract and applicable TenantLocationVersion; nullable FK to TerritorialCalendarVersion, required when PeriodType is Grace and null when PeriodType is Ordinary; when present, calendar version matches the location version; no overlapping periods across all contracts for the same Tenant/Product pair; end null or greater than start |
| TenantLegalIdentity | FK to Tenant; groups one jurisdiction/identifier-type identity |
| TenantLegalIdentityVersion | FK identity; unique monotonic version; no overlapping validity per identity; at most one current version; current normalized identifier unique by (JurisdictionCode, IdentifierType, NormalizedValue) within catalogue |
| TenantLocationVersion | FK location; no overlapping validity for same Tenant/location classification; at most one current Main and one current Legal location per Tenant |
| TerritorialCalendar | PK; unique CalendarCode within catalogue |
| TerritorialCalendarVersion | FK calendar; unique (TerritorialCalendarId, VersionNumber) |
| TerritorialCalendarDay | FK calendar version; unique (TerritorialCalendarVersionId, CalendarDate) |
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
| Deployment | Unique (ProductId, DeploymentCode); conditional unique ProductId for DeploymentType SaaS |
| DeploymentTenant | Unique (DeploymentId, TenantId); lookup (DeploymentId, State, TenantId) as needed |
| Tenant | Lifecycle state and creation timestamp |
| TenantProductContract | (TenantId, ProductId, State) |
| ContractPeriod | (TenantProductContractId, ValidFromUtc) |
| TenantLegalIdentityVersion | (JurisdictionCode, IdentifierType, NormalizedValue) with current-valid uniqueness |
| TenantLocation / Version | (TenantId, LocationType, validity) |
| TerritorialCalendar | Unique CalendarCode |
| TerritorialCalendarVersion | (TerritorialCalendarId, VersionNumber) |
| TerritorialCalendarDay | Unique (TerritorialCalendarVersionId, CalendarDate) |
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

SQL Server, MySQL and PostgreSQL are supported providers. Provider-specific implementation may differ in UUID representation, Unicode storage, JSON storage, timestamp precision, filtered/partial unique indexes, generated columns, check constraints, locking and index syntax. These differences are infrastructure concerns.

The same observable semantics are mandatory across providers for UUID identity and FK integrity; canonical code equality and uniqueness independent of collation; composite Tenant/Product/Deployment/contract consistency; profile-specific cardinalities; temporal validity and non-overlap under concurrent writes; conditional open-request and current-identifier uniqueness; optimistic concurrency and audit sequence atomicity; JSON validation and normalized UTC values; idempotency and external storage recovery; and required index-backed lookup behavior.

Provider parity must be demonstrated by integration tests against each supported database engine, including the conditional one-SaaS-Deployment-per-Product rule and Tenant–Product-wide ContractPeriod non-overlap under concurrent writes. A provider limitation is not permission to weaken a business invariant.

## 16. Design-to-implementation boundary

Issue #8 approves the logical relational design; implementation is a separate, incremental phase. The completed Domain increment implements Product and Deployment aggregates, canonical business codes, Draft/Active/Inactive lifecycle transitions, explicit publication, immutable codes after publication and optimistic version increments. The initial Application increment implements eight lifecycle commands with expected-version checks where applicable, cross-aggregate validation, audit-event drafts and transaction orchestration through Application-owned ports. Initial Product/Deployment Infrastructure persistence and database enforcement are implemented and provider-validated; this does not imply that the remaining model is implemented.

The remaining implementation must be decomposed into independently testable increments. Each increment follows **TEST → RED → Source → GREEN → Coverage**. Tests must assert business and relational invariants, not merely exercise mapping code or inflate coverage.

Remaining work includes the other Domain aggregates and invariants; EF Core mappings/repositories for the rest of the catalogue and evidence model; external storage adapters/workers; provider-specific migrations; API contracts; and provider parity verification for schema evolution. The initial Product/Deployment persistence increment is implemented and provider-validated, including persistent audit and concurrency handling. No migrations have been authored or applied. The initial API host composes Application and Infrastructure, but business HTTP endpoints remain pending. Provider-specific migration design and parity conventions remain in Issue #9.
