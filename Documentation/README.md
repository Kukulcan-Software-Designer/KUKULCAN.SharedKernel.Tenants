# Documentation index — KUKULCAN.SharedKernel.Tenants

**Documentation baseline:** 1.0.28
**Last updated:** 2026-12-23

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
- Current documentation baseline: 1.0.28.
- Current architecture document version: 1.0.22; Product/Deployment Domain, Application and initial Infrastructure persistence increments are implemented and provider-validated; remaining catalogue/evidence persistence and provider migrations remain pending. Its ODT companion is synchronized at version 1.0.22.
- Current Technical Boundaries and Component Responsibilities document version: 1.0.4; it consolidates the 22 approved Issue #7 decisions, the three Issue #7 acceptance criteria, Domain source organization, Product/Deployment Application orchestration, initial Infrastructure persistence and API composition. Its ODT companion is synchronized at version 1.0.4.
- Current Tenant Identity, Lifecycle and Retention document version: 1.0.6.
- Current Functional Model version: 1.0.16; it documents the eight Product/Deployment Application lifecycle commands and the initial provider-validated Infrastructure persistence, audit and concurrency increment; its ODT companion is synchronized at version 1.0.16.
- Current Quality, Testing and Operations document version: 1.0.2; it records the verified full-solution test results, three-provider integration runs, Infrastructure coverage and remaining technical limitations; its ODT companion is synchronized at version 1.0.2.
- Current Data Model and Persistence document version: 1.0.17; it records the implemented Product/Deployment Domain aggregates, eight Application commands and the initial provider-validated Infrastructure persistence increment; remaining model mappings and migrations are pending. Its ODT companion is synchronized at version 1.0.17.
- Current Provider-Neutral Tenant Relational Model document version: 1.0.20; it consolidates the 66 numbered approved Issue #8 decisions, subsequent evidence-storage clarifications, Product/Deployment lifecycle and the initial Infrastructure persistence implementation boundary. Its ODT companion is synchronized at version 1.0.20.
- Revision date: 2026-12-23.
- Approved decisions and issue acceptance criteria take precedence over explanatory summaries.
- Planned or pending behavior must never be described as implemented.
- Markdown is the source of truth. ODT companions are synchronized after the corresponding Markdown content is reviewed and approved.
- Repository execution order and status are maintained in [ROADMAP.md](../ROADMAP.md).

Issue #8 establishes the logical relational design and now includes the initial Product/Deployment Infrastructure persistence increment. Issue #9 remains responsible for provider-specific schema/migration conventions and parity verification; no provider migration has been authored or applied.
