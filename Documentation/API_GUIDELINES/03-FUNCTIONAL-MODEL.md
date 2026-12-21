# Functional Model and Lifecycle

**Document version:** 1.0.0
**Status:** Proposed functional scope; detailed rules pending M2
**Last updated:** 2026-12-21

## Functional responsibility
The service is expected to manage the SaaS tenant catalogue and expose controlled operations for tenant discovery and lifecycle administration. It does not manage end-user accounts, credentials, memberships, roles or permissions.

## Conceptual entities
| Concept | Meaning | Design status |
|---|---|---|
| Product | A KUKULCAN product consuming tenant capabilities | Separation required; attributes pending |
| Deployment | A particular SaaS or On-Premises installation boundary | Separation required; model pending |
| Tenant | A customer/organizational context within a product deployment | Core concept; fields and key pending |
| Tenant lifecycle | Controlled changes to tenant availability/status | States and transitions pending |
| Audit record | Evidence of an administrative or lifecycle action | Contract and retention pending |

## Expected functional capabilities
1. Register a tenant in the SaaS catalogue.
2. Retrieve tenant information within an authorized product/deployment scope.
3. Update approved tenant metadata.
4. Apply lifecycle transitions only when business invariants permit them.
5. Preserve an auditable history of relevant changes.
6. Resolve the single configured tenant locally in On-Premises mode.

These are planned capabilities, not currently implemented endpoints.

## Lifecycle design principles
- Lifecycle states and transitions must be explicit and documented.
- Invalid transitions must be rejected consistently.
- Tenant operational status must not be confused with user account status or authorization.
- Historical traceability must be considered before deciding whether a record can be physically removed.
- The API must not expose internal database entities as public DTOs.

## Conceptual functional flow
Authorized request → authenticate caller → resolve product/deployment boundary → authorize tenant operation → validate business invariants → persist change → record audit evidence → return versioned response.

## Open design questions
Tenant key format, naming rules, uniqueness scope, required metadata, lifecycle states, suspension/reactivation semantics, deletion/retention policy, idempotency, concurrency and audit detail are to be resolved in Issues #5 and #6 and related contracts.
