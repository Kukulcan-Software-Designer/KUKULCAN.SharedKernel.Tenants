# Documentation index — KUKULCAN.SharedKernel.Tenants

**Documentation baseline:** 1.0.41
**Last updated:** 2026-12-24

Markdown files are concise, reviewable project references. Their ODT companions contain expanded explanations, tables and diagrams where appropriate, a cover, revision history, a table of contents, and numbered content pages.

| Subject | Markdown | Extended ODT |
|---|---|---|
| Purpose and Scope | [01-PURPOSE-AND-SCOPE.md](API_GUIDELINES/01-PURPOSE-AND-SCOPE.md) | [01-PURPOSE-AND-SCOPE.odt](API_GUIDELINES/01-PURPOSE-AND-SCOPE.odt) |
| Tenant Identity, Lifecycle and Retention | [02-TENANT-IDENTITY-LIFECYCLE.md](API_GUIDELINES/02-TENANT-IDENTITY-LIFECYCLE.md) | [02-TENANT-IDENTITY-LIFECYCLE.odt](API_GUIDELINES/02-TENANT-IDENTITY-LIFECYCLE.odt) |
| Architecture and Deployment Model | [ARCHITECTURE.md](ARCHITECTURE.md) | [ARCHITECTURE.odt](ARCHITECTURE.odt) |
| Functional Model and Lifecycle | [03-FUNCTIONAL-MODEL.md](API_GUIDELINES/03-FUNCTIONAL-MODEL.md) | [03-FUNCTIONAL-MODEL.odt](API_GUIDELINES/03-FUNCTIONAL-MODEL.odt) |
| HTTP, Security and Audit Contracts | [04-HTTP-SECURITY-AUDIT.md](API_GUIDELINES/04-HTTP-SECURITY-AUDIT.md) | [04-HTTP-SECURITY-AUDIT.odt](API_GUIDELINES/04-HTTP-SECURITY-AUDIT.odt) |
| Data Model and Persistence | [05-DATA-PERSISTENCE.md](API_GUIDELINES/05-DATA-PERSISTENCE.md) | [05-DATA-PERSISTENCE.odt](API_GUIDELINES/05-DATA-PERSISTENCE.odt) |
| Integrations and Internationalization | [06-INTEGRATIONS-I18N.md](API_GUIDELINES/06-INTEGRATIONS-I18N.md) | [06-INTEGRATIONS-I18N.odt](API_GUIDELINES/06-INTEGRATIONS-I18N.odt) |
| Quality, Testing and Operations | [07-QUALITY-OPERATIONS.md](API_GUIDELINES/07-QUALITY-OPERATIONS.md) | [07-QUALITY-OPERATIONS.odt](API_GUIDELINES/07-QUALITY-OPERATIONS.odt) |
| Technical Boundaries and Component Responsibilities | [08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md](API_GUIDELINES/08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md) | [08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.odt](API_GUIDELINES/08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.odt) |
| Provider-Neutral Tenant Relational Model | [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md) | [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.odt](API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.odt) |
| API Guidelines | [API_GUIDELINES.md](API_GUIDELINES.md) | [API_GUIDELINES.odt](API_GUIDELINES.odt) |

## Document governance

- Initial document version: 1.0.0.
- Current documentation baseline: 1.0.41.
- Current architecture document version: 1.0.33; it records transactional suspension/reactivation and the fail-closed Auth/evidence/eligibility and trusted HTTP boundaries. Its ODT companion awaits synchronization after Markdown approval.
- Current Technical Boundaries and Component Responsibilities document version: 1.0.14; it consolidates the 22 approved Issue #7 decisions, the three Issue #7 acceptance criteria, Domain source organization, Product/Deployment Application orchestration, TenantLegalIdentity and TenantReactivation repository ports, TenantLocation and reactivation persistence, SaaS Deployment reservation, current/pending indexes, the AuditEvent validation gap, fail-closed authorization/eligibility adapters and the full-hierarchy `ITerritoryResolver`/calendar concurrency responsibilities. Its ODT companion awaits synchronization after Markdown approval.
- Current Tenant Identity, Lifecycle and Retention document version: 1.0.8; suspension-record creation and reactivation Domain/Application/persistence are implemented, while production Auth/evidence/eligibility adapters, the broader suspension request/approval workflow and trusted HTTP endpoints remain pending. Its ODT companion awaits synchronization after Markdown approval.
- Current Functional Model version: 1.0.24; it records transactional suspension creation and the reactivation request/evidence/review/authorization/execution workflow, with fail-closed external adapters and trusted HTTP endpoints pending. Its ODT companion awaits synchronization after Markdown approval.
- Current Quality, Testing and Operations document version: 1.0.9; it records 222 passing Release tests, 9 opt-in provider skips and Domain coverage of 98.3% line / 97.0% branch. Its ODT companion awaits synchronization after Markdown approval.
- Current Data Model and Persistence document version: 1.0.26; it records suspension/reactivation persistence, transactional Application commands, evidence verification, fresh blocker checks and fail-closed external adapters. Its ODT companion awaits synchronization after Markdown approval.
- Current Provider-Neutral Tenant Relational Model document version: 1.0.35; it records exact suspension/request relationships and provider-compatible open-request uniqueness, together with the approved TerritorialCalendar design and remaining provider/index gaps. Its ODT companion awaits synchronization after Markdown approval.
- Revision date: 2026-12-24.
- Approved decisions and issue acceptance criteria take precedence over explanatory summaries.
- Planned or pending behavior must never be described as implemented.
- Markdown is the source of truth. ODT companions are synchronized after the corresponding Markdown content is reviewed and approved.
- Repository execution order and status are maintained in [ROADMAP.md](../ROADMAP.md).

Issue #8 establishes the logical relational design and includes Product/Deployment, Tenant identity/SaaS lifecycle, Tenant legal-identity, Tenant-location and SaaS suspension/reactivation request/evidence Domain/Infrastructure increments. The latest full Release suite reports 222 passed and 9 opt-in provider integration cases skipped; Domain coverage is 98.3% line / 97.0% branch. On-Premises cardinality enforcement, TenantLocation history/calendar lookup indexes and polymorphic AuditEvent aggregate/actor validation remain pending. The TerritorialCalendar, TerritorialCalendarVersion and TerritorialCalendarDay design, complete canonical territory-resolution contract, effective national-and-territorial holiday sets, configurable working-week/grace calculation, explicit publication and version-adoption lifecycle, immutable historical location snapshots, aggregate concurrency and non-redundant calendar-day index are approved and consolidated in Markdown; their implementation has not started. The provider-aware schema convention is implemented: SQL Server/PostgreSQL use schema `Tenants`, while MySQL uses the configured database without an EF schema qualifier, matching i18n. Provider-specific design-time migration factories exist, but no migration has been authored or applied.
