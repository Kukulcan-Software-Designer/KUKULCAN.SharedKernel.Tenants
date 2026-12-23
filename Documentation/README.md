# Documentation index — KUKULCAN.SharedKernel.Tenants

**Documentation baseline:** 1.0.25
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
- Current documentation baseline: 1.0.25.
- Current architecture document version: 1.0.20.
- Current Technical Boundaries and Component Responsibilities document version: 1.0.2; it consolidates the 22 approved Issue #7 decisions, the three Issue #7 acceptance criteria and the Domain source organization convention used by the Issue #8 implementation.
- Current Tenant Identity, Lifecycle and Retention document version: 1.0.6.
- Current Functional Model version: 1.0.14; it defines the Product/Deployment Draft-to-Active publication lifecycle and post-publication code immutability.
- Current Data Model and Persistence document version: 1.0.15; it records Product and Deployment Domain aggregates as the first completed test-driven implementation increment and distinguishes the remaining pending persistence and migration work. Its ODT companion is synchronized at version 1.0.15.
- Current Provider-Neutral Tenant Relational Model document version: 1.0.18; it consolidates the 66 numbered approved Issue #8 decisions, subsequent evidence-storage clarifications, Product/Deployment publication lifecycle and the implementation boundary: Product and Deployment Domain aggregates are the first completed test-driven increment. The ODT companion is synchronized at version 1.0.18.
- Revision date: 2026-12-23.
- Approved decisions and issue acceptance criteria take precedence over explanatory summaries.
- Planned or pending behavior must never be described as implemented.
- Keep each Markdown and ODT pair aligned; update both version numbers and change-history tables together.
- Repository execution order and status are maintained in [ROADMAP.md](../ROADMAP.md).

Issue #8 establishes the logical relational design. Issue #9 remains responsible for provider-specific schema/migration conventions and parity verification. No provider migration or runtime persistence implementation is implied by Issue #8 documentation.
