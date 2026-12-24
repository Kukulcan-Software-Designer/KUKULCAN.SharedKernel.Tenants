# Technical Boundaries and Component Responsibilities

**Document version:** 1.0.15
**Status:** Issue #7 — 22 decisions consolidated; Auth/HostAuth functional-independence decision approved; Issue #8 Product/Deployment, Tenant identity/profile, TenantLegalIdentity, TenantLocation and SaaS reactivation Domain/Application/persistence increments implemented and documented; suspension-record creation, reactivation submission/evidence, KUKULCAN review, independent authorization/rejection and execution-time evidence/blocker validation are implemented with transactional audit; Auth/evidence/eligibility adapters remain fail-closed and trusted HTTP endpoints plus the broader suspension request/approval workflow remain pending; direct reactivation transitions are internal to Application and Activate() accepts only PendingActivation; On-Premises cardinality, location indexes and polymorphic AuditEvent validation remain pending; territorial hierarchy/calendar contracts approved while resolver/calendar implementation remains pending; AC1, AC2 and AC3 verified at the documented dependency-boundary level
**Last updated:** 2026-12-24
**Scope:** Architecture and technical responsibilities only. This document records approved boundaries and current implementation status; it does not authorize work beyond approved decisions.

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-23 | Establishes the 20 approved Issue #7 technical decisions and maps the Issue acceptance criteria to documentary evidence. |
| 1.0.1 | 2026-12-23 | Aligns provider configuration with the published DatabaseProvider enum, removes the unnecessary Application → SharedKernel package reference, and records the two reconciliation decisions. |
| 1.0.2 | 2026-12-23 | Defines the Domain source organization convention: aggregate entities under Entities by subdomain, value objects under ValueObjects, and enumerations under Enums. |
| 1.0.3 | 2026-12-23 | Documents the implemented Product/Deployment Application command handlers, repository/unit-of-work/audit ports, transactional orchestration and the boundary between tested Application contracts and pending Infrastructure adapters. |
| 1.0.4 | 2026-12-23 | Documents the initial EF Core Infrastructure adapters, provider-neutral persistence configuration, durable audit sequence, serializable unit of work, provider constraint translation, cross-provider validation and explicit limitations. |
| 1.0.5 | 2026-12-23 | Records Tenant profile/SaaS lifecycle and TenantLegalIdentity/version Domain and Infrastructure mappings, the Application repository port, current-identifier uniqueness and three-provider validation. |
| 1.0.6 | 2026-12-23 | Records order-independent legal identity current-version resolution, deterministic history ordering and updated Release verification evidence. |
| 1.0.7 | 2026-12-23 | Records provider-specific Tenants schema mapping, MySQL database-level schema handling aligned with i18n, and provider-specific EF Core design-time migration factories. |
| 1.0.8 | 2026-12-23 | Defines the Application-owned territory-resolution port and its authoritative, fail-closed contract, keeping external territorial reference data outside Domain and preserving resolution provenance in audit. |
| 1.0.9 | 2026-12-23 | Specifies that the resolver returns the complete canonical territorial hierarchy independently of calendar scope and that Infrastructure enforces optimistic concurrency through the TerritorialCalendarVersion aggregate token for Draft day mutations. |
| 1.0.10 | 2026-12-24 | Reconciles the implemented TenantLocation mappings and SaaS Deployment reservation with the source, records current and pending location indexes, identifies the outstanding polymorphic AuditEvent aggregate-reference validation, and refreshes Release test evidence. |
| 1.0.11 | 2026-12-24 | Distinguishes Tenant lifecycle state-transition primitives from the unimplemented authorized administrative workflows and records the direct Suspended-to-Active transition guard gap. |
| 1.0.12 | 2026-12-24 | Implements a Domain guard preventing Activate() from changing Suspended to Active; the authorized reactivation request/review/authorization/execution use cases and lifecycle audit orchestration remain pending. |
| 1.0.13 | 2026-12-24 | Records the reactivation Application commands, repository and blocker/authorization ports, transactional audit and fail-closed external adapters; suspension creation and HTTP endpoints remain pending. |
| 1.0.14 | 2026-12-24 | Adds the suspension command and evidence-verification port, documents cause/evidence checks at review and execution, and records the 222-test Release suite; external adapters and trusted HTTP endpoints remain pending. |
| 1.0.15 | 2026-12-24 | Approves functional independence from Auth/HostAuth, specifies trusted actor-context and operation-specific authorization ports, and gates production administrative HTTP exposure on real integration. |

## 1. Purpose and scope

This document translates the approved functional model into technical responsibilities and boundaries for the independent KUKULCAN.SharedKernel.Tenants service. It defines dependency direction, layer responsibilities, transaction and concurrency expectations, provider configuration, component integration, API contract boundaries, resilience, persistence, identity, audit, errors, internationalization, Tenant lifecycle, idempotency, security, performance, deployment, migrations and quality expectations.

The decisions are architectural constraints for subsequent contract design and implementation. They do not mean that the described runtime behavior, endpoints, persistence, migrations, integrations or operational mechanisms already exist.

## 2. Architectural dependency direction

The dependency direction is:

```mermaid
flowchart TD
    API[API / Composition Root]
    APP[Application]
    DOMAIN[Domain]
    INFRA[Infrastructure]
    MIG[Migrations por proveedor]
    DB[SharedKernel.Database]
    SK[SharedKernel]

    API --> APP
    API --> INFRA
    APP --> DOMAIN
    INFRA --> APP
    INFRA --> DOMAIN
    INFRA --> DB
    MIG --> INFRA
    DOMAIN --> SK
```

Rules:

- API is the composition root and depends on Application and Infrastructure. The current Program registers AddKukulcanTenantsApplication() and AddTenantsInfrastructure(builder.Configuration); the host integration test resolves the Product/Deployment repositories, audit writer and unit of work without running startup migrations or seeding.
- Application depends on Domain.
- Infrastructure implements Application ports and depends on Domain and KUKULCAN.SharedKernel.Database.
- Domain may depend on KUKULCAN.SharedKernel primitives only.
- Provider-specific migration projects depend on Infrastructure and the corresponding provider driver.
- Domain must not know Application, Infrastructure or API. Domain territorial compatibility rules consume only canonical resolved identity values; they never perform lookups or call external reference-data services.
- Application must not know Infrastructure or API.
- Infrastructure must not introduce business rules or HTTP transport responsibilities.
- SaaS consumers use only the published Tenants HTTP contract. They never reference Tenants Infrastructure or access the Tenants database.

The graph describes compile-time dependency direction, not runtime call direction. Infrastructure implements abstractions owned by Application; API composes the implementations at startup.

## 3. Layer and component responsibilities

### 3.1 API

- Owns HTTP endpoints, transport contracts, request/response DTOs and protocol-level concerns.
- Performs structural HTTP validation and translates application outcomes into HTTP responses.
- Composes dependencies and controls host startup.
- Does not implement business rules or access persistence directly.
- Does not expose Domain entities, persistence entities or internal Infrastructure details.

### 3.2 Application

- Orchestrates use cases and coordinates operations.
- Defines ports and abstractions required by use cases.
- Applies use-case preconditions and coordinates authorization/context checks.
- Coordinates local transaction boundaries through abstractions.
- Captures immutable actor/reason metadata and writes audit-event drafts through an Application-owned audit port.
- Uses expected aggregate versions for stale-command detection and translates persistence concurrency failures into application Results.
- The approved design assigns Application ownership of the `ITerritoryResolver` port used by location/calendar assignment use cases; the port is not yet present in the current source tree. When implemented, it will resolve a structured location independently of any requested calendar and return the complete canonical hierarchy: country, jurisdiction, every available Region/Province/Municipality node, exact parent-child relationships, and authoritative source/dataset version. Application will pass the result to Domain, which selects the node matching the calendar scope and validates the exact jurisdiction/scope/territory identity. No concrete reference-data provider will be exposed to Domain.

**Implemented Product/Deployment Application increment**

- MediatR commands and handlers implement create, publish, deactivate and reactivate for Product and Deployment.
- Handlers enforce use-case preconditions and cross-aggregate rules, including preventing Product deactivation while an Active Deployment exists and requiring an Active owning Product for Deployment publication/reactivation.
- `TransactionalCommandHandler` coordinates Begin → use case/audit → Save → Commit, rolls back failed Results and exceptions, and translates `ConcurrencyException` into a failed Result.
- Application owns `IProductRepository`, `IDeploymentRepository`, `IUnitOfWork` and `IAuditEventWriter`; no handler depends on a concrete persistence or audit implementation.
- These commands and transaction contracts are unit-tested. The initial Infrastructure increment now backs the Product/Deployment repository, unit-of-work and audit-writer ports with EF Core adapters, durable audit sequence allocation, serializable transactions and database-enforced optimistic concurrency.
- Does not depend on HTTP, API DTOs, EF Core, database providers or Infrastructure implementations.

### 3.3 Domain

- Owns business concepts, invariants, business rules and valid state transitions.
- Remains independent of transport, persistence, Infrastructure and external services.
- Does not depend on JWT, HTTP claims, authentication mechanisms or presentation text.

**Domain source organization**

- Aggregate roots and other Domain entities are placed under `Entities`, grouped by business subdomain. For example: `Entities/Products` and `Entities/Deployments`.
- Value objects are placed under `ValueObjects`, grouped by the same subdomain. For example: `ValueObjects/Products/ProductCode.cs` and `ValueObjects/Deployments/DeploymentCode.cs`.
- Enumerations are placed under `Enums`, grouped by the same subdomain. For example: `Enums/Products` and `Enums/Deployments`.
- Namespaces follow the folder structure. An entity's supporting value objects and enumerations are referenced explicitly; their placement does not make them entities.
- Domain entities must not be confused with Infrastructure persistence entities. Persistence representations remain exclusively in Infrastructure.

### 3.4 Infrastructure

- Implements persistence, repository/port adapters and external-service adapters, including the adapter for Application-owned `ITerritoryResolver` when its backing authoritative catalogue/service is selected.
- Owns persistence entities, provider-specific behavior and transformations between persistence and domain representations.
- Implements transaction/concurrency mechanisms and technical error translation. When TerritorialCalendarVersion is implemented, Infrastructure will persist the parent aggregate `Version` concurrency token and ensure every Draft TerritorialCalendarDay mutation atomically checks and increments that parent token in the same transaction as the day change and audit sequence; child day rows will not have independent concurrency tokens.
- Does not own business rules or HTTP transport.

**Implemented initial catalogue persistence increments**

- TenantsDbContext extends the shared KukulcanDbContextBase and registers explicit EF Core configurations for Product, Deployment, Tenant, SaaS Tenant lifecycle (created atomically for SaaS profiles), TenantLegalIdentity, TenantLegalIdentityVersion, TenantLocation, TenantLocationVersion, TenantLocationVersionPurpose, TenantSuspension/evidence, TenantReactivationRequest/evidence, SaaS Deployment reservations, audit events and aggregate audit sequences.
- Product, Deployment and TenantLegalIdentity repositories implement Application-owned ports; the TenantReactivation repository and commands implement submission, evidence attachment, KUKULCAN review, authorization/rejection and execution. Reactivation persistence binds requests to the exact Tenant-owned suspension and enforces one open request per Tenant; audit and lifecycle changes commit together. The Auth permission adapter denies all by default; the evidence verifier returns invalid until authoritative sources are configured; and the eligibility adapter throws until authoritative incident/legal/security sources are configured. The suspension-record creation command is implemented, while the broader suspension request/approval workflow, initial activation/archival workflows, trusted HTTP endpoints and TenantLocation repository/location-maintenance use cases remain pending. SaaSTenantLifecycle.Activate() permits only PendingActivation → Active, and direct reactivation/authorization/execution methods are not public Domain entry points. SaaS one-Deployment-per-Product uniqueness is preserved across lifecycle states by a durable `SaaSDeploymentReservation` row keyed by ProductId with a unique DeploymentId and restrictive Product/Deployment relationships; On-Premises deployments are not subject to that reservation. Legal identity and location aggregates resolve current versions by open-ended validity and expose history ordered by VersionNumber, independently of EF Core navigation materialization order. TenantLocation persistence includes composite Tenant-ownership relationships, immutable structured address/time-zone/calendar-reference snapshots, version-specific purpose associations, and unique current-version/current-Main/current-Legal markers. The specified `(TenantId, ValidFromUtc)` location-history index and the `TerritorialCalendarVersionId` lookup index are not present in the current mapping; the latter also awaits the calendar FK. The current source does not yet enforce the On-Premises cardinality of exactly one Tenant per installation or the single protected Tenant association for an On-Premises Deployment; DeploymentTenant and installation orchestration are still unimplemented.
- ProductCode and DeploymentCode use 64-character limits and provider-specific binary collations (SQL Server Latin1_General_100_BIN2, PostgreSQL C, MySQL utf8mb4_bin). JurisdictionCode, IdentifierType and normalized legal identifiers use the same provider-specific binary comparison semantics.
- Current legal identifier uniqueness is enforced by a unique index over jurisdiction, identifier type and a nullable current-value key. SQL Server uses a filtered unique index; PostgreSQL and MySQL use their multiple-NULL unique-index semantics. PostgreSQL check-constraint identifiers are quoted to preserve PascalCase column names.
- Product/Deployment use cases persist audit events and aggregate sequence allocation in the same unit of work as their aggregate changes. Aggregate sequence rows, Product/Deployment rows, Tenant, SaaSTenantLifecycle, TenantLegalIdentity and TenantLocation aggregates use optimistic concurrency tokens. The generic AuditEvent writer validates non-empty required fields and allocates a unique per-aggregate sequence, but it does not yet validate the polymorphic AggregateType/AggregateId reference against the target aggregate or constrain the string ActorType to the approved Human/Service/System vocabulary; both checks remain pending against the normative audit requirement.
- The unit of work uses explicit Serializable transactions and translates EF concurrency and provider unique-constraint failures into the shared concurrency failure contract. Provider error codes are recognized for SQL Server, PostgreSQL and MySQL.
- Provider-specific migration assembly names are selected explicitly, but no migration has been created or applied. Automatic migration and startup seeding are disabled. Automatic EF retry strategies are disabled because retrying execution strategies cannot safely wrap the explicit Serializable transaction workflow as currently implemented.
- GlobalCatalogTenantContext is registered for the current global catalogue entities. Domain-event dispatch is not configured; tracked entities implementing IHasDomainEvents cause a fail-fast error until transactional dispatch is designed and implemented.

### 3.5 Provider-specific migrations

- Each supported database provider has a separate migration project.
- Migration projects own provider-specific schema evolution and tooling.
- Migrations contain no use cases or Domain business rules.
- Only migrations for the explicitly configured provider may be applied.

### 3.6 Shared KUKULCAN components

- **KUKULCAN.SharedKernel:** shared primitives/capabilities may be used where required, without introducing Infrastructure dependencies into Domain.
- **KUKULCAN.SharedKernel.Database:** consumed by Infrastructure through its published contract; not exposed to Domain or SaaS consumers.
- **KUKULCAN.SharedKernel.HostAuth:** owns host-facing authentication and validated identity/context integration. Tenants must not duplicate authentication or identity mechanisms. Tenants remains functionally independent and consumes identity only through a trusted host-supplied boundary; it does not reference HostAuth implementation types or assume unpublished package contracts.
- **KUKULCAN.SharedKernel.Auth:** remains the authoritative identity/membership/RBAC capability. Tenants does not reference Auth implementation or persistence; its Application-owned authorization ports are implemented by an explicit adapter against a verified Auth contract or an approved host-supplied authorization capability.
- **KUKULCAN.SharedKernel.i18n:** an independently hosted translation service consumed through its published HTTP contract. No unpublished NuGet package or parallel translation catalogue may be assumed.
- Every component must be consumed exclusively through a verified, published and compatible contract. A dependency must not violate the approved layer boundaries.

**Repository contract inventory reviewed for Issue #7:**
- KUKULCAN.SharedKernel 1.0.0 is present in central package management and the restored package cache with NuGet package metadata, README and XML API documentation. The Domain project references it; Application has no direct package reference after the Issue #7 dependency reconciliation.
- KUKULCAN.SharedKernel.Database 1.1.0 is present in central package management and the restored package cache with NuGet package metadata, README and XML API documentation. Infrastructure references it; its nuspec also declares a dependency on SharedKernel 1.0.0.
- The Database package documents KukulcanDatabaseOptions, Kukulcan:Database, ConnectionString, DatabaseProvider, IUnitOfWork and provider registration responsibilities. Its published DatabaseProvider enum members are SqlServer, PostgresSql and MySql; the Tenants provider configuration uses these exact names. Tenants schema mapping is provider-aware: SQL Server/PostgreSQL use schema `Tenants`, while MySQL uses the configured database without a schema qualifier, matching i18n.
- The Application project previously had a direct SharedKernel package reference, although the approved Issue #7 dependency graph explicitly shows Domain → SharedKernel and does not include Application → SharedKernel. The unnecessary reference has now been removed; no Application source code used that package.
- Infrastructure consumes the shared database base context and provider configuration contracts for the initial persistence implementation. The API composition root registers the Application and Infrastructure service registrations. Infrastructure unit tests and API integration tests cover the adapters and host dependency registration; separate disposable-database integration runs validate SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4. The latest full Release solution test run reports 222 passed and 9 opt-in provider integration cases skipped; the nine skipped cases cover Product/Deployment, TenantLegalIdentity and TenantLocation provider integration because disposable-database connection variables were not configured. Earlier disposable-provider runs passed Product/Deployment and TenantLegalIdentity integration against SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4; provider model/schema generation tests for the three engines passed for the current TenantLocation model. Domain unit-test coverage after the suspension/reactivation increment is 98.3% line and 97.0% branch. The previously recorded Infrastructure assembly coverage of 91.46% line and 52.12% branch predates TenantLocation and has not been recalculated; the three new TenantLocation EF configurations previously measured 100% line and branch, which is not whole-assembly coverage. Test-only dependencies include EF Core InMemory, EF Core SQLite and coverlet collector. This implementation is an Issue #8 delivery increment and does not change Issue #7 ownership or acceptance criteria.
- HostAuth and i18n are not referenced as NuGet packages in the current solution. HostAuth is a host-facing integration boundary; i18n is an independent HTTP service, not an assumed package. Their published integration contracts must be verified before implementation or dependency adoption.

This inventory verifies the presence and published documentation of the two currently referenced packages; it does not claim that every future component contract has already been validated or that the current scaffold has completed runtime integration.

## 4. Validation responsibilities

Validation is separated by nature:

| Boundary | Responsibility |
|---|---|
| API | HTTP structure, syntax, binding and transport-level validation |
| Application | Preconditions and conditions required to execute a use case |
| Domain | Business invariants and domain rules |
| Infrastructure | Technical persistence/integration constraints and provider failures |

The same condition must not be implemented inconsistently across layers. Domain/Application must not acquire HTTP-specific error codes, and Infrastructure failures must not be misrepresented as business validation.

## 5. Approved technical decisions

### Decision 1 — Dependency direction

The dependency graph in section 2 is authoritative. API is the composition root; Application depends on Domain; Infrastructure implements Application abstractions and depends on Domain and SharedKernel.Database; Domain may use SharedKernel primitives only; provider migrations depend on Infrastructure and their provider driver. Domain and Application remain independent of outer layers. SaaS consumers access Tenants only through its published HTTP API.

### Decision 2 — Layer responsibilities

API owns HTTP transport, structural validation, response/error translation and composition. Application orchestrates use cases and defines ports. Domain owns concepts, invariants and business rules. Infrastructure implements persistence and external adapters. Provider migrations own schema evolution. SharedKernel and SharedKernel.Database provide only their respective published capabilities. HostAuth owns host authentication/identity integration; i18n owns translation service behavior. Validation is assigned to the layer according to its nature as specified in section 4.

### Decision 3 — Transactions and concurrency

- Local transactions are bounded by an Application use case.
- Persistent modifications must be atomic.
- Read-only queries do not require an explicit transaction unless a specific consistency requirement justifies one.
- Application coordinates transactions through abstractions; Infrastructure implements the provider mechanism.
- Optimistic concurrency is the default. Concurrent modifications must be detected; silent overwrites are prohibited.
- No provider-specific mechanism such as rowversion is mandated.
- Transactions must not remain open across external HTTP calls. Distributed atomicity is not assumed.
- Outbox or other cross-service coordination is introduced only when justified by a functional use case.
- Writes must not be retried indiscriminately; idempotency and failure type must be considered.

### Decision 4 — Database configuration and provider selection

The database provider and connection string are read from these exact environment variables:

- `KUKULCAN__DATABASE__PROVIDER`
- `KUKULCAN__DATABASE__CONNECTIONSTRING`

The explicit provider values are SqlServer, PostgresSql and MySql, matching the published KUKULCAN.SharedKernel.Database.Configuration.DatabaseProvider enum exactly. The configuration value is passed to the library contract without a Tenants-specific alias or translation. The provider must not be inferred from the connection string. Missing or invalid configuration, or an unsupported provider, prevents startup. Secrets remain outside the repository. Configuration validity is distinct from effective database availability. Migrations remain provider-specific. API composes the application; Infrastructure registers and implements provider-specific services; Application and Domain remain provider-independent. All Tenants entity tables use schema `Tenants` on SQL Server and PostgreSQL through EF Core default-schema mapping. MySQL follows the i18n implementation and leaves EF schema metadata unset because MySQL schema names are database names; the connection string selects the database containing the Tenants tables. Each migration project provides an `IDesignTimeDbContextFactory<TenantsDbContext>` that configures its own provider, registers logging, and resolves the context through `AddTenantsInfrastructure` from `KUKULCAN.SharedKernel.Database`. The API references all three migration assemblies so the configured assembly is deployed with the host, matching i18n. EF Core migration commands use the selected migration project as both target and startup project to select its factory unambiguously.

**Published-contract verification:** the DatabaseProvider enum in the main branch of KUKULCAN.SharedKernel.Database defines SqlServer, PostgresSql and MySql. The Tenants configuration contract therefore uses those exact values. The package options documentation also identifies Kukulcan:Database and ConnectionString; the Tenants environment-variable names remain the separately approved KUKULCAN__DATABASE__PROVIDER and KUKULCAN__DATABASE__CONNECTIONSTRING.

### Decision 5 — Integration with KUKULCAN components

Tenants consumes each KUKULCAN component exclusively through its published contract and respects that component's architectural responsibility. Integration must not introduce Infrastructure dependencies into Domain or Application. SharedKernel provides common primitives; SharedKernel.Database is used by Infrastructure; i18n is consumed as an independent HTTP service; HostAuth is integrated at the outer host/API authentication boundary; Auth remains the authoritative identity/membership/RBAC capability. Tenants is functionally independent of Auth/HostAuth: its Domain and Application projects must not reference their implementation types, persistence, databases or unpublished packages. Tenants-owned Application ports define only the identity/context and operation-specific authorization capabilities required by its use cases. Infrastructure or the API composition root may provide adapters only after the relevant published contract is verified. Services do not share databases or access each other's persistence. Detailed HTTP contracts, scopes, errors, translation keys, timeouts and retry policies belong to their dedicated decisions/issues.

Development of Tenants must not be blocked on completion of Auth/HostAuth. Test doubles and unconfigured fail-closed adapters permit independent Domain/Application/persistence development. This does not authorize production administrative HTTP operations: those remain gated until HostAuth supplies a validated actor context and a real Auth-backed (or explicitly approved authoritative) authorization adapter is configured and verified.

### Decision 6 — API contracts and model isolation

API owns endpoints, HTTP methods, parameters and request/response DTOs. HTTP DTOs are not Domain entities or value objects. Application does not depend on HTTP DTOs. API maps requests to use-case inputs and use-case results to HTTP responses. Compatible changes may be introduced without breaking existing consumers. Breaking changes require an explicit versioning and transition strategy. API maps known outcomes/errors to HTTP; Domain and Application contain no HTTP status codes or transport dependencies. Infrastructure details are never exposed. SaaS consumers use only published contracts, never internal entities, repositories or models.

### Decision 7 — Integration resilience

External HTTP calls are performed through Infrastructure adapters. Application coordinates through abstractions; Domain makes no external calls. Every external call has an explicit configurable timeout. Retries are bounded and allowed only when technically safe; writes are not retried without idempotency. Each integration defines its behavior when unavailable according to its functional criticality. Security/integrity-essential operations fail safely. Failures, timeouts and retries are recorded without unnecessary secrets or sensitive data. An unavailable external service must not affect operations that do not functionally depend on it. Exact timeout/retry values and per-service policies are not fixed here.

### Decision 8 — Persistence and data access

Only Infrastructure accesses persistence directly. Domain and Application do not depend on EF Core, SQL or database drivers. Repository/port abstractions are owned by Application; persistence entities belong to Infrastructure. Infrastructure maps persistence representations to and from Domain. Application expresses use-case-oriented operations; Infrastructure determines provider execution. Queries do not implicitly modify persisted state. Domain/Application define functional integrity; Infrastructure enforces technical constraints. SQL Server, MySQL and PostgreSQL must exhibit equivalent functional behavior; provider differences remain encapsulated in Infrastructure and migrations. No ORM, repository pattern variant, table design or schema is mandated by this decision.

### Decision 9 — Identity, authorization and Tenant context

HostAuth authenticates users and validates credentials; Tenants must not implement alternative authentication. Tenants remains functionally independent of Auth/HostAuth and receives identity/context and authorization decisions only through decoupled, Tenants-owned Application contracts. Application receives a trusted actor snapshot from the outer host integration; Domain does not depend on JWT, HTTP claims or authentication. ActorReference is an immutable audit/domain snapshot, not an authentication credential and not proof of authorization. It may be constructed for an Application command only from a trusted source; public HTTP request DTOs must never accept or override ActorId, ActorType, ActorSource, roles, permissions or authoritative Tenant context. The API composition boundary derives the actor from HostAuth's validated request context and maps it into the internal command input.

Tenants enforces its own catalogue and operation-specific authorization requirements; successful authentication does not imply authorization. Application-owned authorization ports express the exact decision needed by a use case. The current IReactivationAuthorizationService is specific to lifecycle operations and must not become a duplicate/general-purpose RBAC system. An explicitly configured adapter delegates the decision to Auth's authoritative authorization capability through a verified contract, or to an explicitly approved host-supplied authorization capability. The default/unconfigured adapter denies every operation. Missing or unavailable identity/authorization context fails closed. The target Tenant is validated for each use case and must not be trusted solely because a client supplied a TenantId. Global administrative operations are distinguished from Tenant-restricted operations. Technical actors retain their originating service/system identity and must not be represented as human users; service execution identity also requires a trusted integration, not a caller-supplied body value.

Production administrative HTTP operations must not be exposed/enabled until HostAuth provides validated actor context and real Auth-backed (or explicitly approved authoritative) authorization is configured and verified. This gate does not prevent independent development and testing of Tenants Domain, Application, persistence or fail-closed defaults. This decision does not define concrete roles, permission codes, scopes, claims, endpoint routes or HTTP policies; those require their own approved contracts.

### Decision 10 — Audit and traceability

Tenants defines auditable business operations. Application coordinates audit as part of the use case; Infrastructure persists audit records. Records identify operation, Tenant, human/technical actor, timestamp, outcome and correlation. Ordinary functional operations cannot modify or delete audit history. Audited modifications and their audit records remain consistent and atomic. Technical logs are separate from business audit. Credentials, secrets and unnecessary sensitive data are excluded. An operation requiring mandatory audit must not be confirmed unless its audit record is guaranteed. Audit queries require controlled access; SaaS consumers never access audit persistence directly. Schema, retention, archival and export are not specified here.

### Decision 11 — Errors and exceptions

Domain expresses invariant/rule violations without HTTP status codes. Application distinguishes functional outcomes (success, rejection, not found, conflict, invalid state) from technical failures without depending on HTTP. Infrastructure translates provider/service failures into recognizable technical results or exceptions and does not leak internal details. API maps known outcomes to HTTP using a consistent format and shared error mechanisms only where a compatible published contract exists. Errors must not reveal credentials, connection strings, SQL or other Tenants' data. Authentication/authorization errors respect HostAuth. Technical failures carry correlation; expected functional outcomes are not logged as infrastructure failures, and redundant duplicate logging is avoided. Exact error catalogue, HTTP envelope and translations remain separate contract work.

### Decision 12 — Internationalization

The KUKULCAN i18n service is the single translation service, consumed through its published contract; no parallel catalogue is created. Domain is language-independent. Application returns functional outcomes without presentation text. API resolves consumer-facing messages through i18n. Language is selected from request context or configuration with a defined fallback. Language codes follow the i18n contract; keys are stable and independent of translated text. Internal technical errors are neither translated nor exposed with infrastructure details. i18n unavailability must not affect business rules or persistence; a fallback policy applies to translatable responses, but arbitrary translations must not be invented. Tests cover supported languages, missing translations, unsupported languages and service unavailability. Specific languages, keys, default language and message format are not set here.

### Decision 13 — Tenant lifecycle and states

Domain defines Tenant states and valid transitions according to the already approved functional rules. Application must execute state changes through explicit authorized use cases; generic state updates are not permitted. Infrastructure persists state consistently and applies optimistic concurrency. Auditable changes retain actor, reason, previous/new state and correlation atomically. Consumers read states through published contracts and change them only through authorized operations. Tests cover transitions, concurrency, persistence and audit across all three providers. This decision does not redefine activation, suspension, reactivation or archival business rules. Current implementation status: Tenant and SaaSTenantLifecycle Domain types, separate persistence and basic transition methods exist. The suspension-record creation command and reactivation request/review/authorization/rejection/execution Domain/Application/persistence slice and audit orchestration are implemented; production Auth/HostAuth, authoritative evidence and incident/legal/security adapters remain fail-closed, while trusted HTTP endpoints and the broader suspension request/approval workflow remain pending. Activate() rejects Suspended → Active, and no public direct reactivation method is exposed.

### Decision 14 — Idempotency and repeated operations

Writes define their behavior when repeated. Idempotency keys are used where the use case/risk justifies them; scope, lifetime and storage are decided per use case. Reusing the same key with a different request must not silently execute a second operation. Idempotency coordination is local to the transaction; distributed atomicity is not assumed. Non-repeatable operations document behavior after timeout or connection loss. Safe retries must not create duplicate audit events or new effects. Tests cover duplicates, incorrect key reuse, concurrency and uncertain outcomes. Keys are not mandated for every endpoint, and no universal format or retention is specified.

### Decision 15 — Security and data protection

Domain defines functional restrictions; Application applies use-case authorization; Infrastructure protects storage and access. Reads and writes enforce Tenant boundaries; global operations require explicit authorization. Errors caused by filtering or authorization must not disclose another Tenant's data. Sensitive data is identified and internal details are not exposed unnecessarily. Secrets remain outside source control and logs. External communications are protected; production databases must not use insecure access. Errors, logs and audit minimize sensitive data. Tests cover isolation, unauthorized access, identifier manipulation and accidental leakage across all three providers. Detailed classification, encryption, retention and privacy policies are not fixed here.

### Decision 16 — Performance and scalability

Application defines functional query needs; Infrastructure optimizes persistence; API controls request/response boundaries. Administrative queries must account for growth; large collections use pagination and avoid retrieving unnecessary data. Indexes and optimizations belong to Infrastructure/migrations and must not change functional results between providers. The design must not depend on local session state; multiple concurrent instances are supported. Distributed caching is not mandated without a demonstrated need. Requests and queries have reasonable limits defined by their contracts/use cases. Latency, volume, query duration and saturation are measured; optimization follows evidence. Tests cover pagination, representative volumes, concurrency and equivalent behavior. No SLO, threshold, page size, cache or scaling topology is prescribed here.

### Decision 17 — Environment configuration and secrets

Environment-specific configuration is separated from defaults; functional values are separated from secrets. Sensitive values are supplied through environment variables or an external secret manager, never committed. Missing/invalid mandatory configuration prevents startup when correctness or security depends on it. Configuration is validated at startup; errors identify the setting key but never disclose secret values. Names/contracts remain consistent across environments while values/resources vary. Dynamic reload is not assumed. Tests cover missing, invalid and unsupported configuration and verify that secrets are not exposed. This decision does not alter the approved database variable names or define the complete configuration catalogue.

### Decision 18 — Deployment and migrations

Migrations live in provider-specific projects; Infrastructure contains the application mechanisms; Domain/Application do not depend on migration tooling. Only migrations for the configured provider are executed. Migration execution is explicit and controlled, not automatically run by every API instance at startup; concurrent migration runners must be prevented. Schema and application versions must be compatible. Breaking schema changes require a transition strategy; applied migrations are not retroactively modified. Appropriate permissions and backup/recovery are required before changes where necessary; failures must be identifiable without leaving ambiguous state. Tests cover creation/update on SQL Server, MySQL and PostgreSQL, version compatibility and refusal to start against an incompatible schema. Pipelines, rollback mechanics and schema versioning format are not specified here.

### Decision 19 — Testing and technical quality

Tests are organized by responsibility: Domain invariants/rules/transitions; Application use cases/coordination/results; Infrastructure persistence/integrations/technical behavior; API HTTP contracts/structural validation/response mapping. Domain/Application unit tests are independent of providers and services; test doubles do not replace real integration tests. Persistence integration tests run against SQL Server, MySQL and PostgreSQL with equivalent behavior. Each change includes tests for the behavior it changes; bugs are reproduced by tests; coverage-only tests are prohibited. The mandatory workflow is **TEST → RED → Source → GREEN → Coverage → PR → merge**. Coverage is an indicator, not a substitute for requirements; tests assert observable behavior. CI blocks integration when required checks fail. No minimum coverage percentage, tool or threshold is established here.

### Decision 20 — API contract versioning and compatibility lifecycle

Published API contracts have an explicit versioning policy. Compatible changes must not require all consumers to update immediately. Breaking changes require a new contract version or a controlled transition. Previous versions have explicit maintenance and retirement policies. Consumers can identify the contract version they use. Compatibility tests protect existing consumers from unintended breaking changes. The concrete versioning mechanism, support duration and retirement schedule must be defined in the relevant API contract before implementation.

### Decision 21 — Published database provider identifiers

The provider values accepted by KUKULCAN__DATABASE__PROVIDER are exactly the names of the published KUKULCAN.SharedKernel.Database.Configuration.DatabaseProvider enum: SqlServer, PostgresSql and MySql. Tenants must not introduce aliases, alternate spellings or a translation layer for provider identifiers. Provider selection remains explicit and is never inferred from the connection string. The package published contract is authoritative for the enum identifiers.

### Decision 22 — Application dependency alignment

The Application project depends on Domain and must not reference KUKULCAN.SharedKernel directly under the approved dependency graph. The direct package reference was removed because no Application source uses its APIs and the graph assigns the SharedKernel dependency to Domain. Application may use shared capabilities only through abstractions owned by the appropriate layer. Any future direct dependency requires an explicit architectural decision and demonstrated contract need.

## 6. Cross-cutting rules and non-goals

- Approved functional rules remain authoritative; these technical decisions do not redefine Tenant business policy.
- Contracts for authentication, permissions, HTTP routes, error envelopes, translation keys, timeout values, retry counts, data schema, retention, SLOs and migration rollback remain owned by their dedicated design work.
- No implementation mechanism is implied where this document deliberately leaves a choice open.
- No Domain/Application dependency on Infrastructure, API, EF Core, SQL, drivers, HTTP or presentation concerns is permitted.
- No consumer may bypass a published service contract or access another component's persistence.
- Failure handling is specific to the dependency and use case; essential security/integrity operations fail safely.
- Approved behavior and planned behavior must be described distinctly.

## 7. Issue #7 acceptance criteria verification

GitHub Issue #7 defines three acceptance criteria. The following verification is documentary; it does not claim that runtime functionality has been implemented.

| Issue #7 acceptance criterion | Documentary evidence | Result |
|---|---|---|
| Layer responsibilities and dependency rules are documented. | Sections 2–4 define the dependency graph, compile-time rules, each layer's responsibilities and validation ownership. Decisions 1–2 reinforce them. | **Satisfied — documented** |
| Shared libraries are consumed through verified published contracts. | Section 3.6 and Decisions 5, 21 and 22 verify that Domain and Infrastructure reference the published SharedKernel 1.0.0 and SharedKernel.Database 1.1.0 NuGet packages, inspect their package metadata and XML API documentation, and align provider identifiers with the published enum. The unnecessary Application → SharedKernel reference was removed. This verifies dependency-boundary and published-contract selection; it does not claim runtime API usage. HostAuth/i18n contracts remain prerequisites before future adoption. | **Satisfied — dependency boundaries and published contracts verified; runtime integration deferred.** |
| HostAuth and i18n responsibilities are explicit. | Section 3.6; Decisions 5, 9 and 12 explicitly assign authentication/identity to HostAuth and translation to the independent i18n service. | **Satisfied — responsibilities and boundaries documented** |

### Acceptance conclusion

AC1, AC2 and AC3 are verified at the documented architecture/dependency-boundary level. For AC2, Domain and Infrastructure reference the published SharedKernel and SharedKernel.Database NuGet packages, their package metadata and XML API contracts were inspected, provider identifiers match the published enum, and the unnecessary Application → SharedKernel reference was removed. No current production source invokes those package APIs; runtime API integration is deferred and is not claimed as delivered by this design issue. HostAuth and i18n are not yet consumed; their published integration contracts must be verified before future adoption.

Issue #7 may be considered complete after the Markdown/ODT pair is synchronized, the final repository diff is reviewed, and the acceptance evidence is checked against the live Issue. This conclusion does not authorize implementation, publication, PR creation, merge or Issue closure.

## 8. Implementation boundary

This Issue is design/documentation work. It does not introduce or authorize production code, tests, endpoints, Domain entities, persistence models, database schema, migrations, provider implementations, authentication integrations, i18n clients, startup dependency checks, caching, audit storage or operational policies. Those changes require their own approved scope and must follow the project engineering workflow.

## 9. Document control

- Repository: `Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants`
- Owning issue: GitHub Issue #7 — Define technical boundaries and component responsibilities.
- Approved decision count: 22.
- Source of truth: this Markdown document; its ODT companion must remain synchronized.
- Revision date: 2026-12-23.
