# M01 — Architecture and Deployment Model Changelog

This changelog tracks approved and delivered documentation changes for the GitHub Issues belonging to Milestone M01. It is intentionally separate from the repository-root `CHANGELOG.md`, which remains the product/release changelog.

## Issue #3 — Define the hybrid SaaS and On-Premises architecture

### FEATURES

- **Approved SaaS central-catalogue availability policy:** tenant resolution and validation operations that require the central `KUKULCAN.SharedKernel.Tenants` catalogue must fail safely when that service is unavailable.
- **Constrained cache usage:** cached tenant information may optimize operations only when their explicit contracts permit it; cache contents cannot become an alternative authorization source or bypass required central validation.
- **Independent operation for unrelated workloads:** operations that do not require central tenant lookup may continue only when tenant isolation, security and consistency remain intact.
- **Deterministic recovery model:** dependent operations resume against the authoritative central catalogue after service recovery; no shadow tenant identities or local substitute authorities are created.
- **On-Premises independence reaffirmed:** local tenant resolution and administration remain independent of Internet connectivity and central Tenants availability.

### CHANGES

- Updated `Documentation/ARCHITECTURE.md` to version 1.0.1 with the approved availability policy, operational boundaries and remaining technical decisions.
- Updated `Documentation/ARCHITECTURE.odt` to version 1.0.1, including its cover metadata, revision history and availability-policy section.
- Updated the architecture documentation index to expose this Milestone changelog.
- Kept detailed HTTP error mapping, retry limits, cache lifetime/invalidation, health reporting and telemetry in the technical-contract scope; these details are not treated as implemented.

### Scope and implementation status

- This issue closes a functional architecture decision only.
- No domain entities, persistence schema, migrations, business endpoints, authorization implementation, cache implementation or runtime fallback mechanism are introduced by this change.
- The root `CHANGELOG.md` is not overwritten because it is the repository-wide release history, not an M01 issue changelog.
