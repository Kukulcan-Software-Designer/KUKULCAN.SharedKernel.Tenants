# Functional Model and Lifecycle

**Document version:** 1.0.1
**Status:** Proposed functional scope aligned with approved M1 architecture principles; detailed rules pending M2
**Last updated:** 2026-12-21

## Functional responsibility
The service owns the central SaaS tenant catalogue and exposes controlled operations for tenant discovery and lifecycle administration. The catalogue is the sole SaaS authority and is consumed through the HTTP API only. Tenants does not manage end-user accounts, credentials, memberships, roles, permissions, sessions or product business data.

## Approved deployment principles
- Deployment mode is explicit per installation: SaaS or On-Premises. It is never inferred or switched automatically.
- SaaS has one central authoritative catalogue. Product-local shadow catalogues and substitute tenant identities are prohibited.
- On-Premises has exactly one tenant configured and protected during installation; resolution and administration are local.
- A SaaS host must verify central Tenants availability before completing startup. If unavailable, it must not enable the application and must display a Tenants-unavailable error screen.
- A Tenants outage after successful startup follows the approved runtime fail-safe policy. Detailed operation rules are summarized in ARCHITECTURE.md and must be reflected in the relevant contracts.
- SaaS login presents username, password and a tenant selector. On-Premises login presents username and password only; tenant context comes from protected local installation configuration.
- Product, Deployment and Tenant are distinct identity dimensions. Their detailed relationships and cardinalities remain assigned to Issue #4.

## Conceptual entities
| Concept | Meaning | Design status |
|---|---|---|
| Product | A KUKULCAN product consuming tenant capabilities | Separation required; attributes pending |
| Deployment | A particular SaaS or On-Premises installation boundary | Separation required; model pending |
| Tenant | A customer/organizational context; its exact relationship to Product and Deployment remains to be defined | Core concept; fields, key and cardinalities pending Issue #4 |
| Tenant lifecycle | Controlled changes to tenant availability/status | States and transitions pending |
| Audit record | Evidence of an administrative or lifecycle action | Contract and retention pending |

## Expected functional capabilities
1. Register a tenant in the SaaS catalogue.
2. Retrieve tenant information within an authorized product/deployment scope through the HTTP API.
3. Update approved tenant metadata.
4. Apply lifecycle transitions only when business invariants permit them.
5. Preserve an auditable history of relevant changes.
6. Resolve and administer the single configured tenant locally in On-Premises mode.

These are planned capabilities, not currently implemented endpoints.

## Lifecycle design principles
- Lifecycle states and transitions must be explicit and documented.
- Invalid transitions must be rejected consistently.
- Tenant operational status must not be confused with user account status or authorization.
- Historical traceability must be considered before deciding whether a record can be physically removed.
- The API must not expose internal database entities as public DTOs.
- Cache data cannot become a separate source of SaaS tenant authority or bypass required central validation.

## Conceptual functional flow
Authorized request → authenticate caller → resolve product/deployment boundary → authorize tenant operation → validate business invariants → persist change → record audit evidence → return versioned response.

## Open design questions
Tenant key format, naming rules, uniqueness scope, required metadata, lifecycle states, suspension/reactivation semantics, deletion/retention policy, idempotency, concurrency and audit detail are to be resolved in Issues #5 and #6 and related contracts.
