# Purpose and Scope

**Document version:** 1.0.0
**Status:** Initial documentation baseline — design in progress
**Last updated:** 2026-12-21

## Purpose
KUKULCAN.SharedKernel.Tenants is an independent .NET Web API intended to provide tenant catalogue and tenant lifecycle capabilities to products in the KUKULCAN ecosystem. Its central role applies to SaaS deployments; it is not a mandatory dependency for On-Premises installations.

## Goals
- Provide a controlled source of tenant information for SaaS deployments.
- Define explicit boundaries between product, deployment and tenant identities.
- Support independent On-Premises installations with one locally configured tenant.
- Offer stable HTTP contracts to authorized KUKULCAN consumers.
- Preserve relational behavior across SQL Server, MySQL and PostgreSQL.
- Make lifecycle changes traceable and externally visible messages localizable.

## Out of scope
The service is not an identity provider, user directory, membership manager, role/permission authority, session server, or business-data database. Those responsibilities belong to Auth, HostAuth, and the consuming product. Tenant-specific business rules and final lifecycle states remain subject to the design issues.

## Consumers and boundaries
| Consumer / component | Expected relationship |
|---|---|
| SaaS product host | Calls the central Tenants API using an approved service identity. |
| On-Premises product host | Uses its locally configured tenant; no central Tenants dependency. |
| KUKULCAN.SharedKernel.Auth | Owns user identity and authentication concerns. |
| KUKULCAN.SharedKernel.HostAuth | Integrates host authentication, context and authorization contracts. |
| Product modules | Consume tenant context; they do not become tenant catalogue authorities. |

## Delivery status
The repository currently contains a .NET 10 layered solution scaffold and a liveness endpoint. Tenant business rules, business endpoints, database schema, migrations and authorization contracts have not yet been implemented. Follow ROADMAP.md and the linked GitHub Issues before treating planned behavior as delivered.
