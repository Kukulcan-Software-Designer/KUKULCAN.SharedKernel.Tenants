# Architecture and Deployment Model

**Document version:** 1.0.1
**Status:** M1 architecture decisions progressively approved; detailed domain and technical contracts remain pending
**Last updated:** 2026-12-21

## Approved deployment model

| Concern | SaaS | On-Premises |
|---|---|---|
| Tenant catalogue | Central Tenants service | Local application configuration/storage |
| Tenant cardinality | Multiple tenants, subject to product policy | One configured tenant |
| Tenant administration | Authorized central operations | Local product administration |
| Internet dependency | Required only where SaaS service connectivity is needed | Not required for ordinary tenant resolution |
| Login tenant selection | Username, password and tenant selector | Username and password; tenant from protected local configuration |
| Central service outage | Operations requiring central tenant resolution or validation fail safely; unrelated operations may continue when isolation is not compromised | No effect on local tenant resolution |

The On-Premises tenant identifier is established during installation and protected from modification through the login request. The product must not call the central Tenants service to resolve its only tenant.

## Approved SaaS central-service availability policy

The central Tenants catalogue is authoritative for SaaS tenant records. When `KUKULCAN.SharedKernel.Tenants` is unavailable:

1. Any operation that requires resolving or validating a tenant against the central catalogue must fail safely. The host must not grant access or proceed with a tenant-sensitive operation when the required tenant state cannot be reliably established.
2. Cached tenant data may be used as a performance optimization only where the operation's contract explicitly permits it. A cache is not an implicit authorization source, an alternative authority, or permission to bypass required central validation.
3. Operations that do not require a central tenant lookup may continue, provided they do not weaken tenant isolation, rely on unverified tenant state, or otherwise compromise security and consistency.
4. When central service availability is restored, dependent operations may resume using the authoritative catalogue. Recovery must not create shadow tenant identities, local substitute records, or implicit fallback authorities.
5. On-Premises operation is independent of this availability policy: local tenant resolution and administration must continue without Internet access or central-service availability.

This policy is an approved functional architecture decision. Detailed error mapping, retry limits, cache lifetime/invalidation, health reporting and operational telemetry belong to the relevant technical and HTTP contracts and must be specified before implementation.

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

## Isolation dimensions

Product identity, deployment identity and tenant identity are distinct dimensions. The architecture must not infer one from another or permit a tenant identifier supplied by an untrusted caller to override the authenticated and authorized context. The precise data model and enforcement points are pending the corresponding M1–M4 decisions.

## Architectural decisions still pending

Aggregate boundaries, tenant identifiers, lifecycle states, uniqueness rules, provisioning workflows, tenancy lookup contracts, service-to-service identity, endpoint versioning and data partitioning must be closed through their corresponding GitHub Issues before implementation. The SaaS central-service availability policy described above is approved; its detailed HTTP and operational mechanisms remain pending.

## Delivery status

The repository currently contains a .NET 10 layered solution scaffold and a liveness endpoint. Tenant business rules, business endpoints, database schema, migrations and authorization contracts have not yet been implemented. Approved architecture decisions must not be interpreted as implemented runtime behavior.
