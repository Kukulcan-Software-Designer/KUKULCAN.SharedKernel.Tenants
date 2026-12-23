# Documentation index — KUKULCAN.SharedKernel.Tenants

**Documentation baseline:** 1.0.10
**Last updated:** 2026-12-23
**Author:** Juan Manuel Pardo García (jpardokukulcan)

Markdown files are concise, reviewable project references. Their ODT companions contain expanded explanations, tables and diagrams where appropriate, a cover, a revision history, a table of contents, and numbered content pages.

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
| API Guidelines | [API_GUIDELINES.md](API_GUIDELINES.md) | [API_GUIDELINES.odt](API_GUIDELINES.odt) |

## Document governance
- Initial document version: 1.0.0.
- Current architecture document version: 1.0.6.
- Current Technical Boundaries and Component Responsibilities document version: 1.0.1; it consolidates the 22 approved Issue #7 decisions and the three Issue #7 acceptance criteria.
- Current Tenant Identity, Lifecycle and Retention document version: 1.0.5.
- Current Functional Model version: 1.0.10; other API Guidelines and topic-document versions remain at their individually recorded versions.
- Revision author: Juan Manuel Pardo García (jpardokukulcan).
- Revision date: 2026-12-23.
- Issue #4 approved Product–Tenant subscriptions, deployment cardinalities, the complete contract lifecycle, location-change governance, territorial calendars, audit rules and On-Premises update entitlement. Functional Model version 1.0.4 incorporated the subsequently approved cancellation, future-period annulment and territorial recalculation clarifications. Version 1.0.5 adds the six approved Issue #6 SaaS registration decisions; version 1.0.6 adds the independent product-selector eligibility rule approved as Decision 7; version 1.0.7 adds Tenant administration use cases, On-Premises initial configuration/local administration, and functional validation, conflict and missing-resource scenarios. Version 1.0.8 adds administrative SaaS catalogue search by legal name and legal identifiers, and individual Tenant consultation by TenantId; version 1.0.9 defines partial legal-name matching and exact jurisdiction-aware normalized legal-identifier matching; version 1.0.10 makes AND the default for multiple criteria and permits OR only when explicitly requested.
- The Functional Model Markdown and ODT content are aligned at version 1.0.10. The ODT was opened and processed with LibreOffice 26.8.3.1 from the Arch Linux package repositories. Its page header and revision history show version 1.0.10, and its refreshed table of contents includes page references for all new sections. The complete 35-page PDF rendering was visually reviewed, including the cover, table of contents and all numbered content pages; the temporary PDF and page images were removed after review. Keep each Markdown and ODT pair aligned; update both version numbers and change-history tables together.
- Approved decisions and issue acceptance criteria take precedence over explanatory summaries.
- Planned or pending behavior must never be described as implemented.
- Repository execution order and status are maintained in [ROADMAP.md](../ROADMAP.md).

- Issue #7: the technical-boundaries specification version 1.0.1 records all 22 approved decisions. Its acceptance matrix verifies AC1, AC2 and AC3 at the documented architecture/dependency-boundary level. AC2 evidence covers the published NuGet dependencies and inspected contracts; it does not claim runtime API usage. Provider identifiers match the published DatabaseProvider enum, and the unnecessary Application → SharedKernel package reference has been removed. HostAuth/i18n contracts must still be verified before those integrations are adopted.
