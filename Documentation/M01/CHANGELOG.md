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


## Issue #4 — Define product, deployment and tenant relationships

### APPROVED DECISIONS
- **D1 — Central SaaS catalogue and product subscriptions:** one central company catalogue; a company may contract one or multiple products; an explicit Tenant–Product relationship controls visibility in each product selector; no product-specific tenant catalogues.
- **D2 — Shared SaaS deployment:** one shared deployment per product serves every tenant subscribed to that product. All such tenants use the same latest application and SharedKernel library versions maintained by KUKULCAN. Different products retain independent deployments/release schedules.
- **D3 — Independent On-Premises deployments and updates:** each customer installation is an independent deployment. For `xx.yy.zzz`, `xx` major-version and `yy` feature updates are paid; only `zzz` security updates are free. The installed `KUKULCAN.UPGRADES` service checks daily, is JSON-configurable and automatically downloads eligible free `zzz` security updates.
- **Logical cardinalities:** one shared SaaS deployment per product serves multiple subscribed tenants; Product–Tenant is many-to-many through subscriptions; an On-Premises deployment has exactly one locally configured tenant. One product may have multiple On-Premises installations. The reverse cardinality from a local tenant to installations remains open.

### DOCUMENTATION CHANGES
- Added approved SaaS Tenant–Product subscription behavior, shared per-product SaaS deployment, On-Premises independent deployment and version entitlement rules to the architecture and functional model.
- Updated repository README and roadmap summaries to reflect the approved decisions.
- Recorded that automatic installation/restart/rollback and update transport/security mechanics remain pending technical/operational contracts; approval of automatic downloading must not be misrepresented as approval of unattended installation.

### IMPLEMENTATION STATUS
- These are approved design decisions only. No subscription model, deployment registry, update client, repository protocol, automatic download or installation mechanism is implemented by this documentation change.
- Exact keys, relational constraints/cardinalities, subscription lifecycle, trusted product identity and tenant-isolation enforcement remain subject to their owning design issues.

### ADDITIONAL APPROVED FUNCTIONAL DECISIONS
- **Contract periods:** exactly four durations (6 months, 1 year, 2 years, 5 years); natural-date validity boundaries; month-end-preserving duration calculation; no overlapping periods for a Tenant–Product pair; future duration changes may be repeated before start but are rejected if they create overlap.
- **Natural expiry and grace:** expiry is the day after the inclusive final validity date; five working days of grace use the Tenant's territorial calendar. Access and selector visibility change at the approved boundaries; renewal/re-contracting preserves historical periods and identities.
- **Voluntary cancellation:** Tenant supplies mandatory free text; cancellation is effective the next natural date; five-working-day grace; revocation during grace restores current and linked future periods; after grace the cancellation is irreversible. A new contract for the same product is prohibited until the grace period has ended.
- **Administrative cancellation:** exactly one cause from the extensible five-code catalogue and a mandatory internal description; only a current period may be cancelled; linked future periods are cancelled by the same operation and share one grace period. Cause and description are visible only to KUKULCAN and expressly authorized internal users. KUKULCAN may revoke during grace; revocation after grace is exceptional and requires a new express KUKULCAN authorization and audit record. If an administrative cancellation starts while a voluntary cancellation request is pending, both operations remain independently audited and KUKULCAN must expressly resolve their combined effects to prevent duplicate or incompatible grace periods. The inverse is also approved: while an administrative cancellation is pending, the Tenant may submit a voluntary-cancellation request; both operations remain independent audit records and KUKULCAN must expressly resolve their combined effects under the same rule.
- **Future periods:** a Tenant may request independent annulment of a scheduled future period without cancelling the current period, but execution requires express KUKULCAN authorization. A reason is mandatory, and the request, decision and resulting annulment are audited. The reason format, effective timing and grace effects remain unspecified. Future-period duration may be changed repeatedly before start, subject to allowed durations and non-overlap.
- **Location changes:** Tenant request, one pending request at a time, KUKULCAN authorization of the exact requested location, mandatory rejection reason, Tenant withdrawal while pending and unrestricted resubmission after resolution. Previous location remains active until authorization. Country/territory names and codes are preserved historically.
- **Territorial calendars:** Spain national + autonomous-community holidays; Mexico national + state holidays; United States federal + state holidays. Authorization of a location change expressly includes authorization to recalculate every grace period still active across all products, applying the new calendar from each period's first day and recalculating both start and end dates. The location-change authorization and recalculation authorization are separately identified in audit history. Calendar-source updates alone never recalculate ongoing grace periods.
- **Audit:** every contract-state transition is independently recorded with old/new state, natural date, actor and reason when applicable. Location requests, decisions and withdrawals, before/after grace calculations, territorial codes/names and references to the authorized location change are retained for reconstruction.
- **Date semantics:** functional dates are natural dates without a time component and are interpreted using the Tenant's registered country/location context. Event timestamps required for audit remain separate metadata.

### DOCUMENTATION CHANGES
- Expanded the Functional Model Markdown/ODT companion to include the approved Tenant–Product contract lifecycle, grace rules, voluntary/administrative cancellation, future-period annulment/modification, location-change governance, territorial calendars and immutable audit requirements.
- Corrected the On-Premises update entitlement text to the final approved policy: paid `xx` and `yy`; free `zzz` security updates only.
- Updated Architecture, README, ROADMAP and documentation index summaries to match the final policy and refer to the detailed Functional Model.

### IMPLEMENTATION STATUS
- These are approved functional design decisions only. No contract engine, location workflow, holiday-calendar provider, subscription persistence, audit pipeline or UPGRADES client behavior is implemented by this documentation change.

### DOCUMENTATION CORRECTION — Functional Model 1.0.4
- Removed unapproved lifecycle behavior and incorporated the decisions approved during the Issue #4 functional review: no same-product re-contracting during voluntary grace; exceptional post-grace administrative revocation only with a new express KUKULCAN authorization; KUKULCAN-authorized independent annulment of future periods with mandatory reason and audit; and symmetric handling/audit of concurrent operations in both directions: administrative cancellation while voluntary cancellation is pending, and voluntary cancellation requested while administrative cancellation is pending. In either case both operations remain independent records and KUKULCAN must expressly resolve their combined effects.
- Restricted administrative cancellation causes and descriptions to KUKULCAN and expressly authorized internal users.
- Clarified that an authorized location change includes express authorization to recalculate all still-active grace periods from each period's first day using the new territorial calendar, with separate audit identification of both decisions and recalculation of both boundary dates.
- Replaced the inherited Functional Model ODT structure with a complete companion generated from the current Markdown source, including a regenerated contents section and removal of superseded draft sections and pending-state descriptions.

<!-- Workflow smoke-test marker: documentation-only change. -->
