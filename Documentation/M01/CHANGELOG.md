# M01 — Architecture and Deployment Model Changelog

This changelog tracks approved and delivered documentation changes for the GitHub Issues belonging to Milestone M01. It is intentionally separate from the repository-root `CHANGELOG.md`, which remains the product/release changelog.

## Issue #3 — Define the hybrid SaaS and On-Premises architecture

### FEATURES
- **A1 — Independent SaaS service:** central Tenants is independently deployable and operable from consuming products.
- **A2 — HTTP-only SaaS consumption:** SaaS consumers use the Tenants HTTP API exclusively; direct database and persistence access are prohibited.
- **A3 — Single SaaS authority:** the central catalogue is the sole authority for SaaS tenant records; product-local shadow catalogues, shadow identities and substitute authorities are prohibited.
- **A4 — Explicit deployment mode:** every installation explicitly configures SaaS or On-Premises mode; autodetection, automatic switching and failure-triggered fallback are prohibited.
- **A5 — Startup dependency and runtime fail-safe:** a SaaS host cannot complete startup or enable the application unless central Tenants is available; it must display a Tenants-unavailable error screen otherwise. An outage after successful startup follows the previously approved runtime fail-safe policy.
- **A6 — Local On-Premises authority:** each On-Premises installation configures and protects exactly one tenant during installation and resolves/administers it locally without Internet or central Tenants dependency.
- **A7 — Responsibility separation:** Tenants owns the SaaS tenant catalogue, not identity, user management, RBAC, sessions or product business data; Auth, HostAuth and consuming products retain those responsibilities as applicable.

### CHANGES
- Reviewed and aligned repository-level README and ROADMAP with the approved hybrid deployment architecture.
- Updated the architecture Markdown and ODT to version 1.0.2 with A1–A7, AC1–AC13, SaaS/On-Premises login selection, distinct Product/Deployment/Tenant identity boundaries and the approved deployment comparison and the distinction between SaaS startup gating and runtime fail-safe behavior.
- Updated API Guidelines, Purpose and Scope, Functional Model, HTTP/Security/Audit, Data/Persistence, Integrations/i18n and Quality/Operations Markdown and ODT companions to version 1.0.1.
- Updated the documentation index to identify current document versions and maintain Markdown/ODT parity.
- Consolidated AC1–AC13 in GitHub Issue #3 and both architecture document formats, including login tenant selection and the distinct Product/Deployment/Tenant identity invariant; all criteria remain unchecked until their evidence is reviewed.
- Corrected the architecture Markdown acceptance-criteria list to render AC1–AC13 as separate items; aligned Purpose and Scope login-selection wording and removed a premature Product-to-Deployment cardinality statement from the Functional Model pair, leaving it to Issue #4.
- Aligned README, ROADMAP and Functional Model summaries with the approved SaaS/On-Premises login selection and distinct Product/Deployment/Tenant identity dimensions; retained unresolved cardinalities in Issue #4.
- Completed pending-decision traceability by assigning relational modelling/provider parity to Issues #8–#9 and mapping all remaining technical, security, HTTP and operational details to their owning Issues in Issue #3 and both architecture formats.
- Preserved the product/release root changelog; this issue-specific history remains in `Documentation/M01/CHANGELOG.md`.
- Kept detailed startup probes, timeouts, retry policy, health/readiness representation, error codes, error-screen implementation, HTTP error mapping, cache lifetime/invalidation and telemetry in the appropriate technical-contract scope.

### Scope and implementation status
- A1–A7 are approved architecture principles, not implemented runtime capabilities.
- No domain entities, persistence schema, migrations, business endpoints, authorization implementation, cache implementation, startup dependency check or runtime fallback mechanism is introduced by this documentation change.
- Issue #3 remains open until its scope and acceptance criteria have been fully consolidated and verified.
