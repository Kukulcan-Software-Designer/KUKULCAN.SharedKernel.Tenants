# Architecture and Deployment Model

**Document version:** 1.0.0
**Status:** Initial architecture baseline; detailed boundaries are tracked by M1
**Last updated:** 2026-12-21

## Approved deployment model
| Concern | SaaS | On-Premises |
|---|---|---|
| Tenant catalogue | Central Tenants service | Local application configuration/storage |
| Tenant cardinality | Multiple tenants, subject to product policy | One configured tenant |
| Tenant administration | Authorized central operations | Local product administration |
| Internet dependency | Required only where SaaS service connectivity is needed | Not required for ordinary tenant resolution |
| Login tenant selection | Username, password and tenant selector | Username and password; tenant from protected local configuration |
| Central service outage | SaaS tenant-management operations may be unavailable; consumers must fail safely | No effect on local tenant resolution |

The On-Premises tenant identifier is established during installation and protected from modification through the login request. The product must not call the central Tenants service to resolve its only tenant.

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
Product identity, deployment identity and tenant identity are distinct dimensions. The architecture must not infer one from another or permit a tenant identifier supplied by an untrusted caller to override the authenticated and authorized context. The precise data model and enforcement points are pending M1–M4 decisions.

## Architectural decisions still pending
Aggregate boundaries, tenant identifiers, lifecycle states, uniqueness rules, provisioning workflows, tenancy lookup, service-to-service identity, endpoint versioning, data partitioning and failure policies must be closed through their corresponding GitHub Issues before implementation.
