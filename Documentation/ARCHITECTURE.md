# Architecture and Deployment Model

**Document version:** 1.0.2
**Status:** M1 architecture principles A1–A7 approved; detailed domain and technical contracts remain pending
**Last updated:** 2026-12-21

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
- **AC10 — Identity-boundary separation:** Product identity, Deployment identity and Tenant identity are distinct dimensions; one must not be inferred from another or used to bypass product/deployment/tenant isolation. Detailed relationships and cardinalities remain assigned to Issue #4.
- **AC11 — Responsibility separation:** Tenants does not own identity, user management, RBAC, sessions or product business data; those responsibilities remain with Auth, HostAuth and consuming products as applicable.
- **AC12 — Documentation consistency:** architecture and related Markdown/ODT documentation consistently records the approved principles, distinguishes approved behavior from pending technical contracts and does not describe unimplemented runtime behavior as delivered.
- **AC13 — Scope integrity:** no domain entities, persistence schema, migrations, business endpoints, authorization runtime, cache implementation or startup dependency implementation is introduced as part of this architecture/documentation issue.

## Logical layers
- API: ASP.NET Core host, HTTP transport, validation boundary, OpenAPI and dependency composition.
- Application: use-case orchestration and application-facing abstractions.
- Domain: tenant concepts and invariants, after functional decisions are approved.
- Infrastructure: persistence and external adapters.
- Migrations: provider-specific EF Core migration assemblies for SQL Server, MySQL and PostgreSQL.

## Dependency direction
API → Application → Domain
API → Infrastructure → Application / database abstractions
Infrastructure → Domain
Migrations for each provider → Infrastructure + provider driver

KUKULCAN.SharedKernel supplies shared primitives and KUKULCAN.SharedKernel.Database supplies the database foundation. Exact responsibilities and versions must be verified against published package contracts when implementation begins.

## Responsibility and integration boundaries
- SaaS consumers use the central Tenants HTTP API; they do not connect directly to its persistence.
- Tenants owns SaaS tenant catalogue data and its lifecycle administration.
- Auth owns user identity and authentication; HostAuth provides host-facing authentication, context and authorization integration.
- Product modules own their business data and business rules.
- On-Premises tenant configuration and administration remain local to the installation.

## Pending decision ownership and traceability

A1–A7 and the additional deployment invariants are approved. The following items are deliberately outside Issue #3; each has an explicit downstream owner and must be resolved there before the corresponding implementation:

| Pending decision area | Owning issue |
|---|---|
| Product, Deployment and Tenant relationships, logical cardinalities and cross-product isolation dimensions | #4 |
| Tenant identifiers, lifecycle states/transitions, uniqueness and retention rules | #5 |
| Tenant business rules, provisioning and functional lookup/use cases | #6 |
| Technical layer boundaries, deployment configuration, startup dependency checks, readiness and component responsibilities | #7 |
| Relational keys, constraints, relational relationships and data-partitioning representation | #8 |
| SQL Server, MySQL and PostgreSQL mapping, migration conventions and provider parity | #9 |
| HTTP resources, routes, DTOs, versioning, status codes, idempotency and protocol retry semantics | #10 |
| Service-to-service identity, authorization scopes, trusted context and tenant-isolation enforcement | #11 |
| Audit events, stable error codes, error envelopes and internationalization/error presentation contracts | #12 |
| End-to-end SaaS tenant selection/resolution and independent On-Premises resolution | #20 |
| Operational health/telemetry, deployment verification and release readiness | #21 |

These are pending detailed contracts, not unresolved A1–A7 architecture principles. No implementation may invent their behavior or treat it as approved by this issue.

## Delivery status
The repository currently contains a .NET 10 layered solution scaffold and a liveness endpoint. Tenant business rules, business endpoints, database schema, migrations, production authorization contracts and the SaaS startup dependency check have not yet been implemented. Approved architecture decisions must not be interpreted as implemented runtime behavior.
