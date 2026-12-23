# Documentation index — KUKULCAN.SharedKernel.Tenants

**Documentation baseline:** 1.0.26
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
- Current documentation baseline: 1.0.26.
- Current architecture document version: 1.0.21; Product/Deployment Domain and Application lifecycle increments are implemented, while Infrastructure persistence remains pending.
- Current Technical Boundaries and Component Responsibilities document version: 1.0.3; it consolidates the 22 approved Issue #7 decisions, the three Issue #7 acceptance criteria, Domain source organization and the implemented Product/Deployment Application orchestration boundary; its ODT companion is synchronized at version 1.0.3.
- Current Tenant Identity, Lifecycle and Retention document version: 1.0.6.
- Current Functional Model version: 1.0.15; it documents the eight implemented Product/Deployment Application lifecycle commands, transaction orchestration, audit drafts and cross-aggregate guards; its ODT companion is synchronized at version 1.0.15.
- Current Data Model and Persistence document version: 1.0.16; it records the implemented Product/Deployment Domain aggregates and eight Application commands, while identifying concrete Infrastructure adapters, durable audit, database enforcement and migrations as pending; its ODT companion is synchronized at version 1.0.16.
- Current Provider-Neutral Tenant Relational Model document version: 1.0.19; it consolidates the 66 numbered approved Issue #8 decisions, subsequent evidence-storage clarifications, Product/Deployment lifecycle and the current implementation boundary across Domain, Application and Infrastructure; its ODT companion is synchronized at version 1.0.19.
- Revision date: 2026-12-23.
- Approved decisions and issue acceptance criteria take precedence over explanatory summaries.
- Planned or pending behavior must never be described as implemented.
- Keep each Markdown and ODT pair aligned; update both version numbers and change-history tables together. ODT companions affected by an implementation increment must be synchronized before that documentation update is considered complete.
- Repository execution order and status are maintained in [ROADMAP.md](../ROADMAP.md).

Issue #8 establishes the logical relational design. Issue #9 remains responsible for provider-specific schema/migration conventions and parity verification. No provider migration or runtime persistence implementation is implied by Issue #8 documentation.
