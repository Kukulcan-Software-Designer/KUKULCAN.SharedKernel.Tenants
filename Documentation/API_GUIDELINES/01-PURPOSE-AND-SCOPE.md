# Purpose and Scope

**Document version:** 1.0.1
**Status:** Initial scope baseline aligned with approved M1 architecture principles
**Last updated:** 2026-12-21

## Purpose
KUKULCAN.SharedKernel.Tenants is an independent .NET Web API that owns the central SaaS tenant catalogue and its administration. It is deployable and operable separately from consuming products. It is not a mandatory dependency for On-Premises installations.

## Goals
- Provide the sole authoritative tenant catalogue for SaaS deployments.
- Expose the catalogue to SaaS consumers exclusively through the Tenants HTTP API.
- Define explicit boundaries between product, deployment and tenant identities.
- Support independent On-Premises installations with exactly one locally configured tenant.
- Preserve relational behavior across SQL Server, MySQL and PostgreSQL.
- Make lifecycle changes traceable and externally visible messages localizable.

## Approved deployment boundaries
- Every installation explicitly configures SaaS or On-Premises mode. No automatic detection, mode switching or failure-triggered fallback is permitted.
- SaaS product hosts consume the central catalogue through its HTTP API only. Direct database or persistence access is prohibited.
- A SaaS host cannot complete startup when central Tenants is unavailable. It must remain unavailable and display an error screen identifying the dependency failure.
- If Tenants becomes unavailable after successful startup, the approved runtime fail-safe policy applies. Operations requiring central tenant resolution/validation fail safely; unrelated operations may continue only when isolation, security and consistency remain intact.
- On-Premises installs one protected tenant during installation and resolves/administers it locally without Internet or central Tenants dependency.
- SaaS login presents username, password and a tenant selector. On-Premises login presents username and password only; the tenant comes from protected local installation configuration.

## Out of scope
The service is not an identity provider, user manager, RBAC authority, session server or business-data owner. Those responsibilities belong to Auth, HostAuth and the consuming product, as applicable. Tenant-specific business rules and final lifecycle states remain subject to the design issues.

## Consumers and boundaries
| Consumer / component | Expected relationship |
|---|---|
| SaaS product host | Calls the central Tenants HTTP API using an approved service identity; never accesses its persistence directly. |
| On-Premises product host | Uses its one locally configured tenant; no central Tenants dependency. |
| KUKULCAN.SharedKernel.Auth | Owns user identity and authentication concerns. |
| KUKULCAN.SharedKernel.HostAuth | Integrates host authentication, context and authorization contracts. |
| Product modules | Consume tenant context and own business data; they do not become SaaS tenant catalogue authorities. |

## Delivery status
The repository currently contains a .NET 10 layered solution scaffold and a liveness endpoint. Tenant business rules, business endpoints, database schema, migrations, production authorization contracts and SaaS startup dependency checks have not yet been implemented. Follow ROADMAP.md and the linked GitHub Issues before treating planned behavior as delivered.
