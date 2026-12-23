# Architecture and Deployment Model

**Document version:** 1.0.22
**Status:** M1 principles A1–A7, Issue #7 technical boundaries and Issue #8 provider-neutral relational model approved; Product/Deployment Domain, Application and initial Infrastructure persistence increments implemented and validated against all three providers; remaining model persistence and provider-specific migrations pending
**Last updated:** 2026-12-23

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-21 | Initial architecture and deployment scope. |
| 1.0.1 | 2026-12-21 | Approved central SaaS catalogue availability and fail-safe behavior; clarified cache limits and On-Premises independence. |
| 1.0.2 | 2026-12-21 | Approved architecture principles A1–A7, including independent service, HTTP-only SaaS consumption, explicit deployment mode, startup dependency and responsibility separation. |
| 1.0.4 | 2026-12-21 | Added approved Issue #4 Product–Deployment–Tenant relationships, logical cardinalities and downstream decision ownership. |
| 1.0.5 | 2026-12-23 | Corrected the dependency direction and linked the consolidated Issue #7 technical boundaries and component responsibilities. |
| 1.0.6 | 2026-12-23 | Aligned provider identifiers with the published DatabaseProvider enum and removed the unused Application → SharedKernel reference. |
| 1.0.7 | 2026-12-23 | Linked the Issue #8 provider-neutral relational model and clarified that logical relational decisions are approved while provider-specific migrations remain pending. |
| 1.0.8 | 2026-12-23 | Reconciled remaining Issue #8 ownership references so the approved logical model is distinguished from Issue #9 provider-specific DDL and migrations. |
| 1.0.9 | 2026-12-23 | Updated the architecture summary to include the approved RegistrationReference-based evidence-storage lifecycle before Tenant creation. |
| 1.0.10 | 2026-12-23 | Aligned the architecture status with the approved immutable ActorReference persistence rule in Issue #8. |
| 1.0.11 | 2026-12-23 | Aligned the architecture status with the approved separation of stable evidence-retention policy identities and immutable policy versions. |
| 1.0.12 | 2026-12-23 | Aligned the architecture summary with the explicit current primary evidence-storage location and verified migration/promotion rules. |
| 1.0.13 | 2026-12-23 | Aligned the architecture status with the required EvidenceStorageOperation reference to its exact logical storage destination. |
| 1.0.14 | 2026-12-23 | Aligned the architecture status with exact EvidenceDisposalExecution-to-Dispose-operation linkage and same-evidence-version integrity. |
| 1.0.15 | 2026-12-23 | Documented the exact Upload/copy and Verify operation references maintained by EvidenceStorageMigration, including same-evidence-version and target-location integrity. |
| 1.0.16 | 2026-12-23 | Documented the exact Upload/copy and Verify operation references maintained by EvidenceStorageReplica, including same-evidence-version, replica-location and operation-type integrity. |
| 1.0.17 | 2026-12-23 | Added the approved append-only inventory of all physical evidence copies for disposal authorizations, including storage-operation blocking, reconciliation and per-copy execution. |
| 1.0.18 | 2026-12-23 | Enforced one active disposal authorization per evidence version and exact same-target/version/location Dispose operation linkage; clarified immutable target identity and audited progress. |
| 1.0.19 | 2026-12-23 | Clarified composite authorization/target evidence-version integrity and provider-equivalent conditional uniqueness for active authorizations and Dispose operations. |
| 1.0.20 | 2026-12-23 | Aligned architecture status with the approved Product/Deployment Draft-to-Active publication lifecycle and the start of Domain implementation. |
| 1.0.21 | 2026-12-23 | Records the initial Product/Deployment Application command and transaction orchestration increment while keeping concrete Infrastructure persistence and provider migrations pending. |
| 1.0.22 | 2026-12-23 | Records the initial Product/Deployment EF Core persistence, repositories, durable audit sequence, SaaS Deployment reservation and provider-validated transactional concurrency implementation; identifies remaining mappings and migration work. |

## Approved architectural decisions

### A1 — Independent SaaS service
`KUKULCAN.SharedKernel.Tenants` is an independent central SaaS service, deployable and operable separately from the products that consume it. Its deployment and lifecycle are not coupled to an individual product release.

### A2 — HTTP API as the only SaaS consumption boundary
SaaS product hosts and other SaaS consumers access the central tenant catalogue exclusively through the Tenants HTTP API. They must not access its database, persistence assemblies, tables or database credentials directly. The HTTP API is the integration and compatibility boundary.

### A3 — Single authoritative SaaS catalogue
The central Tenants catalogue is the sole authority for SaaS tenant records. A consuming product must not maintain an alternative local tenant catalogue, shadow tenant identities or substitute records. A cache is not another authority and cannot bypass required central validation.

### A4 — Explicit deployment mode
Every product installation must explicitly configure its deployment mode as SaaS or On-Premises. The mode must not be inferred automatically, changed automatically, or switched as a fallback after a failure.

### A5 — SaaS startup dependency and runtime outage behavior
The central Tenants service is a mandatory dependency for completing the startup of a SaaS product host.
- During SaaS host startup, availability of `KUKULCAN.SharedKernel.Tenants` must be verified. If unavailable, the host must not complete startup or enable the application. It must display an error screen explicitly identifying the Tenants service as unavailable.
- Once the SaaS application has completed startup, a subsequent Tenants outage follows the approved runtime fail-safe policy:
  1. Operations requiring tenant resolution or validation against the central catalogue must fail safely. Access must not be granted and tenant-sensitive work must not proceed when authoritative tenant state cannot be established.
  2. Cached tenant data may be used only where the individual operation contract explicitly permits it. Cache is a performance optimization, not an authorization source or alternative authority.
  3. Operations that do not require central tenant resolution or validation may continue only if tenant isolation, security and consistency remain intact.
  4. After recovery, dependent operations resume against the authoritative central catalogue. No local substitute authority or shadow tenant identity may be created.
- The startup gate is distinct from runtime fail-safe behavior. Permission for unrelated operations to continue applies only after successful startup.
- On-Premises operation is not subject to the central service startup dependency or runtime outage policy.

The exact startup probe, timeout, retry strategy, readiness/health representation, error code, screen presentation and runtime HTTP error mapping remain technical/operational contract work and must be specified before implementation.

### A6 — Local On-Premises tenant authority
Each On-Premises installation has exactly one tenant configured and protected during installation. Tenant resolution and administration are local. Ordinary operation must not require Internet access, a call to the central Tenants service or a shared SaaS control plane. Login input cannot select or override the configured tenant.

### A7 — Separation of responsibilities
Tenants owns the SaaS tenant catalogue and its administration. It is not an identity provider, user manager, RBAC authority, session server or owner of product business data. Those responsibilities remain with KUKULCAN Auth, HostAuth and consuming products, as applicable.

## Approved deployment model

| Concern | SaaS | On-Premises |
|---|---|---|
| Deployment mode | Explicitly configured as SaaS | Explicitly configured as On-Premises |
| Tenants service | Independent central service, separately deployable | Not required |
| Tenant authority | Central Tenants catalogue is the sole authority | One locally configured tenant |
| Catalogue consumption | Tenants HTTP API only; no direct persistence access | Local protected configuration/storage |
| Tenant cardinality | Multiple tenants, subject to product policy | Exactly one tenant per installation |
| Tenant administration | Authorized operations through the central API | Local product administration |
| Startup dependency | Central Tenants availability is mandatory to complete host startup | No central Tenants or Internet dependency |
| SaaS host startup failure | Do not enable the application; display a Tenants-unavailable error screen | Not applicable |
| Runtime central outage | Apply approved fail-safe policy after successful startup | No effect on local tenant resolution |
| Login tenant selection | Username, password and tenant selector | Username and password; tenant from protected local configuration |

Product identity, deployment identity and tenant identity are distinct dimensions. The architecture must not infer one from another or permit an untrusted caller to override trusted context.

## SaaS central-service availability policy
The central Tenants catalogue is authoritative for SaaS tenant records. The startup dependency and runtime outage behavior are separate conditions defined in A5. Cache use, recovery and continuation of unrelated operations must remain within the limits of A3 and A5.

Detailed error mapping, retry limits, cache lifetime/invalidation, health reporting, startup checks and operational telemetry belong to the relevant technical and HTTP contracts and must be specified before implementation.

## Approved Product, Deployment and Tenant relationships — Issue #4

### D1 — Central SaaS tenant catalogue and product subscriptions
- KUKULCAN operates one central `KUKULCAN.SharedKernel.Tenants` service and one authoritative SaaS catalogue of companies (Tenants).
- A Tenant represents a company. Its identity is global within the central SaaS catalogue and is not duplicated for each product.
- A company may contract one or multiple KUKULCAN applications.
- An explicit Tenant–Product subscription/assignment determines the products for which that company is entitled to appear and operate.
- Each product's tenant selector returns only companies with a subscription/contract for that product. For example, ATLAS may show E1 while Ixchel shows E2 and E3; a company contracting both products appears in both selectors.
- Product consumers must be identified through a trusted service-to-service mechanism. A caller-supplied product identifier alone is not authoritative. The exact authentication, authorization and HTTP contracts remain assigned to Issues #10 and #11.
- Product subscription is a SaaS catalogue concern. It does not create a separate tenant catalogue for each product.

### D2 — Shared SaaS deployment per product
- Each SaaS application runs on one shared deployment for all companies that have contracted that application; it is not deployed separately for each Tenant.
- All tenants subscribed to the same SaaS product use the same deployed application version.
- KUKULCAN maintains each SaaS product deployment on the latest published application version and KUKULCAN SharedKernel library versions. Customers receive these updates as part of the SaaS service; they do not purchase each update separately.
- Different products, such as ATLAS and Ixchel, have distinct product deployments and may have independent release/version schedules.
- Tenant isolation is logical and must be enforced within the shared product deployment. A shared deployment does not imply shared access to another Tenant's data.

### D3 — Independent On-Premises deployments and update entitlement
- An On-Premises installation is an independently operated deployment of the purchased product. It is not part of the shared SaaS deployment.
- The customer retains the purchased application version unless an update is obtained under the update policy.
- On-Premises application versions use the three-component format `xx.yy.zzz` with this commercial rule:
  - `xx` represents paid major-version updates; `yy` represents paid feature updates; `zzz` represents free security updates. Only increments to `zzz` are free.
  - Therefore, from `1.0.000`, `1.0.001` is a free security update, while `1.1.000` and `2.0.000` are paid updates.
- The installed `KUKULCAN.UPGRADES` service checks KUKULCAN update repositories automatically once per day. Its behavior and schedule can be configured through a JSON configuration file.
- Eligible free `zzz` security updates are downloaded automatically by UPGRADES; `yy` feature updates are paid. A major `xx` update is not an automatically entitled free update and requires the corresponding purchase/contract.
- This decision approves automatic checking and downloading of eligible free updates. Automatic installation, restart timing, rollback, staged rollout, repository authentication, package integrity verification and entitlement validation remain technical/operational contracts to be specified before implementation.

### Approved logical cardinalities
| Relationship | SaaS | On-Premises |
|---|---|---|
| Product → Deployment | Exactly one shared deployment per SaaS product in this model | One product may have multiple independent deployments, one per customer installation |
| Deployment → Tenant | One shared product deployment serves multiple subscribed tenants | Exactly one locally configured tenant per installation, as required by A6 |
| Product ↔ Tenant | Many-to-many through the explicit Tenant–Product subscription | Local tenant context is installation-bound; central SaaS subscriptions do not govern local resolution |

The reverse cardinality from an On-Premises Tenant to its installations is not constrained by this decision. These are the approved logical architecture cardinalities. Issue #8 has now defined the provider-neutral keys, foreign keys, uniqueness constraints and relational representation in [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). Provider-specific DDL, migration conventions and parity verification remain assigned to Issue #9.

### Product, Deployment and Tenant relationship summary
| Dimension | SaaS | On-Premises |
|---|---|---|
| Product | Identifies the KUKULCAN application contracted by a company | Identifies the purchased application installed by the customer |
| Deployment | One shared deployment per SaaS product, serving all subscribed tenants | Independent deployment per customer installation |
| Tenant | One global company identity in the central catalogue; visible only in products it has contracted | Exactly one locally configured tenant per installation, under A6 |
| Product availability | Explicit Tenant–Product subscription controls selector visibility and access eligibility | Local installation/product entitlement; no central SaaS tenant subscription is required for local tenant resolution |
| Version policy | All tenants of a product run the latest version maintained by KUKULCAN | Purchased version retained; `xx` major and `yy` feature updates paid; `zzz` security updates free and automatically downloaded by UPGRADES |

These decisions establish the functional relationship and deployment/update policy. The complete approved Tenant–Product contract lifecycle, cancellation rules, location-change workflow, territorial calendars and audit requirements are specified in `Documentation/API_GUIDELINES/03-FUNCTIONAL-MODEL.md`. Issue #8 has approved the provider-neutral identifiers, relational cardinalities and constraints in `Documentation/API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md`; Issue #9 owns provider-specific DDL and migrations. Deployment registration, trusted product identity, isolation enforcement and update protocol remain owned by their respective downstream issues.

## Provider-neutral relational model — Issue #8

Issue #8 consolidated its 66 numbered approved decisions and the subsequent approved clarifications on pre-Tenant evidence storage, conditional ContractPeriod calendar references, immutable ActorReference snapshots, immutable evidence-retention policy versions and explicit primary evidence-storage location tracking into [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). The design defines separate SaaS central and On-Premises local catalogue profiles; Product, Deployment, Tenant and DeploymentTenant cardinalities; TenantProductContract and ContractPeriod; legal identity/location and territorial calendar versioning; append-only audit with complete actor snapshots; registration requests and evidence (including RegistrationReference-scoped storage operations before Tenant creation and audited transactional Tenant assignment); stable retention-policy identities with immutable rule versions; retention/disposal; and external evidence storage operations, migration and replicas. Each EvidenceStorageOperation references its exact same-catalogue EvidenceStorageLocation and retains provider/location codes as immutable operation-time snapshots. EvidenceDisposalExecution references its exact Dispose operation and enforces same-evidence-version integrity. EvidenceStorageMigration references its exact Upload/copy and Verify operations; both must belong to the migration's evidence version and target location. EvidenceStorageReplica likewise references its exact Upload/copy and Verify operations at the replica location, with matching evidence-version and operation-type integrity. EvidenceDisposalAuthorization covers all extant physical copies, including historical copies, through immutable append-only EvidenceDisposalTarget records; new copy/replica/migration operations are blocked while authorization is active, and reconciliation can append newly discovered targets without rewriting prior inventory. Each target has one exact Dispose operation and execution, enforced by authorization/target/operation composite integrity and provider-equivalent conditional uniqueness; at most one Pending/Approved authorization exists per evidence version. The inventory identity is immutable while target progress is audited, and authorization completes only after every inventoried copy is successfully disposed. TenantEvidenceVersion.PrimaryStorageLocationId identifies the current verified primary location, remains nullable only until a verified primary copy exists, and becomes required once the evidence version is available. Migration and replica promotion change that reference only after hash verification, transactionally and with audit/concurrency controls.

The logical model defines UUID/GUID identity, provider-neutral types, composite referential integrity, uniqueness and temporal constraints, indexes, optimistic concurrency and local transaction boundaries. SQL Server, MySQL and PostgreSQL must preserve equivalent semantics. Issue #9 owns provider-specific schema/migrations and provider parity verification. No entities, mappings, migrations or runtime persistence behavior are claimed as implemented by this documentation decision.

## Issue #3 acceptance criteria

The following criteria define when the hybrid architecture scope is complete. They are aligned with GitHub Issue #3 and are not statements that runtime behavior has already been implemented.

- **AC1 — Independent service:** the central SaaS Tenants service has a deployment and operational lifecycle independent of consuming products.
- **AC2 — HTTP-only consumption:** SaaS consumers access the central catalogue only through the Tenants HTTP API; direct database, table, credential and persistence-assembly access is prohibited.
- **AC3 — Single SaaS authority:** the central catalogue is the sole authority for SaaS tenant records; product-local alternative catalogues, shadow identities and substitute authorities are prohibited.
- **AC4 — Explicit deployment mode:** every installation explicitly configures SaaS or On-Premises mode; automatic detection, automatic switching and failure-triggered mode fallback are prohibited.
- **AC5 — SaaS startup gate:** a SaaS host verifies central Tenants availability before completing startup. If unavailable, it does not complete startup or enable the application and displays an error screen identifying the unavailable Tenants service.
- **AC6 — Runtime outage behavior:** after successful startup, operations requiring central tenant resolution or validation fail safely; cache is used only when the operation contract explicitly permits it; unrelated operations continue only if isolation, security and consistency remain intact.
- **AC7 — Recovery authority:** after central service recovery, dependent operations resume against the central catalogue without creating local substitute authorities or shadow tenant identities.
- **AC8 — On-Premises independence:** each On-Premises installation configures and protects exactly one tenant during installation; resolution and administration are local and do not require Internet or central Tenants availability; login input cannot override the configured tenant.
- **AC9 — Login tenant selection:** SaaS login presents username, password and a tenant selector; On-Premises login presents username and password only, and obtains the tenant from protected local installation configuration.
- **AC10 — Identity-boundary separation:** Product identity, Deployment identity and Tenant identity are distinct dimensions; one must not be inferred from another or used to bypass product/deployment/tenant isolation. Logical relationships and cardinalities are specified in Issue #4, and the provider-neutral relational representation is approved in Issue #8; provider-specific DDL and migrations remain assigned to Issue #9.
- **AC11 — Responsibility separation:** Tenants does not own identity, user management, RBAC, sessions or product business data; those responsibilities remain with Auth, HostAuth and consuming products as applicable.
- **AC12 — Documentation consistency:** architecture and related Markdown/ODT documentation consistently records the approved principles, distinguishes approved behavior from pending technical contracts and does not describe unimplemented runtime behavior as delivered.
- **AC13 — Scope integrity:** no domain entities, persistence schema, migrations, business endpoints, authorization runtime, cache implementation or startup dependency implementation is introduced as part of this architecture/documentation issue.

## Technical boundaries and component responsibilities — Issue #7

The detailed, approved technical dependency graph, layer responsibilities, validation boundaries, transaction/concurrency rules, provider configuration, component contracts, resilience, persistence, identity, audit, errors, internationalization, Tenant lifecycle, idempotency, security, performance, deployment/migrations, testing and API contract versioning are consolidated in [08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md](API_GUIDELINES/08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md), with its synchronized ODT companion.

The authoritative compile-time dependency direction is:

- API → Application and API → Infrastructure (API is the composition root).
- Application → Domain.
- Infrastructure → Application, Domain and KUKULCAN.SharedKernel.Database.
- Domain → KUKULCAN.SharedKernel primitives only.
- Provider-specific Migrations → Infrastructure and the corresponding provider driver.

Infrastructure implements Application-owned abstractions. Domain and Application do not depend on Infrastructure or API. SaaS consumers use only the published Tenants HTTP contract and never access Tenants persistence. Component dependencies must be verified against published compatible contracts before adoption.

The technical specification records 22 approved Issue #7 decisions. It defines architectural constraints, not implemented runtime behavior. The exact downstream contracts remain owned by their respective issues.

## Responsibility and integration boundaries
- SaaS consumers use the central Tenants HTTP API; they do not connect directly to its persistence.
- Tenants owns SaaS tenant catalogue data and its lifecycle administration.
- HostAuth owns host-facing authentication and validated identity/context integration; Tenants applies catalogue authorization rules without duplicating authentication.
- The independent i18n service owns translation; the API resolves presentation messages through its published contract.
- Product modules own their business data and business rules.
- On-Premises tenant configuration and administration remain local to the installation.

## Pending decision ownership and traceability

A1–A7 and the additional deployment invariants are approved. The following items are deliberately outside Issue #3; each has an explicit downstream owner and must be resolved there before the corresponding implementation:

| Pending decision area | Owning issue |
|---|---|
| Provider-neutral Product, Deployment, Tenant, contract, audit, request, evidence and storage relational model | #8 (approved; consolidated in 09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md) |
| Provider-specific schema/migrations and cross-provider parity verification | #9 |
| Cross-product isolation enforcement and trusted product identity | #11 |
| Tenant identifiers, lifecycle states/transitions, uniqueness and retention rules | #5 |
| Tenant business rules, provisioning and functional lookup/use cases | #6 |
| Technical layer boundaries, deployment configuration, startup dependency checks, readiness and component responsibilities | #7 |
| Provider-neutral relational keys, constraints, relationships, indexes and profile isolation | #8 (approved; see the Issue #8 relational model) |
| Provider-specific relational mapping, migration conventions and SQL Server/MySQL/PostgreSQL parity | #9 |
| HTTP resources, routes, DTOs, versioning, status codes, idempotency and protocol retry semantics | #10 |
| Service-to-service identity, authorization scopes, trusted context and tenant-isolation enforcement | #11 |
| Audit events, stable error codes, error envelopes and internationalization/error presentation contracts | #12 |
| End-to-end SaaS tenant selection/resolution and independent On-Premises resolution | #20 |
| Operational health/telemetry, deployment verification and release readiness | #21 |

These are pending detailed contracts, not unresolved A1–A7 architecture principles. No implementation may invent their behavior or treat it as approved by this issue.

## Delivery status
The repository contains a .NET 10 layered solution with implemented Product/Deployment Domain and Application lifecycle increments and an initial Infrastructure persistence implementation. Product/Deployment EF Core mappings, repositories, SaaS Deployment reservation, durable audit sequence and serializable unit-of-work behavior have been validated against SQL Server, MySQL and PostgreSQL. The API composition root registers Application and Infrastructure. The remaining Tenant/evidence model, business endpoints, provider-specific migrations, production authorization contracts and SaaS startup dependency check are not yet implemented. Automatic schema migration and seeding are disabled. Approved architecture decisions must not be interpreted as implemented runtime behavior.
