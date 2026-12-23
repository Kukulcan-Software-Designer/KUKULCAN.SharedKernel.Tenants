# KUKULCAN.SharedKernel.Tenants — Project Roadmap

## Purpose
KUKULCAN.SharedKernel.Tenants is an independent tenant-management Web API and the sole authoritative catalogue for SaaS tenants in the KUKULCAN ecosystem. It is deployed and operated separately from consuming products. On-Premises installations use a single locally configured tenant and do not depend on the central service.

## Approved deployment architecture
- **Independent service:** the central SaaS Tenants service has its own deployment and operational lifecycle.
- **SaaS API boundary:** SaaS consumers access the catalogue exclusively through the Tenants HTTP API. Direct database/persistence access is prohibited.
- **Single SaaS authority:** product-local alternative catalogues, shadow tenant identities and substitute authorities are prohibited.
- **Explicit mode:** each installation explicitly configures SaaS or On-Premises. No autodetection, automatic mode switching or failure-triggered fallback is allowed.
- **SaaS startup:** a SaaS host must verify central Tenants availability before completing startup. If unavailable, it must not enable the application and must show an error screen identifying the unavailable service.
- **Runtime outage:** after successful startup, a Tenants outage invokes the approved fail-safe policy. Operations requiring central tenant resolution/validation fail safely; unrelated operations may continue only when isolation, security and consistency remain intact.
- **On-Premises:** exactly one tenant is configured and protected during installation; resolution and administration are local and do not require Internet or central Tenants availability.
- **Responsibilities:** Tenants owns the SaaS tenant catalogue, not identity, user management, RBAC, sessions or product business data. Auth, HostAuth and consuming products retain those responsibilities as applicable.
- **Login tenant selection:** SaaS login uses username, password and a tenant selector; On-Premises login uses username and password, with the tenant supplied by protected local installation configuration.
- **SaaS product subscriptions:** one global company catalogue; each company may contract one or more products, and each product selector shows only its subscribed companies.
- **SaaS deployments and versions:** one shared deployment per product serves all subscribed tenants; KUKULCAN maintains the latest application and SharedKernel library versions.
- **On-Premises deployments and versions:** each installation is independent. Under `xx.yy.zzz`, `xx` major-version and `yy` feature updates are paid; only `zzz` security updates are free and automatically downloaded by the installed, daily-checking, JSON-configurable `KUKULCAN.UPGRADES` service. Automatic installation behavior remains unspecified.
- **Identity dimensions:** Product, Deployment and Tenant remain distinct. Issue #8 approves their provider-neutral identifiers, relational cardinalities and integrity constraints; Issue #9 owns provider-specific schema/migrations and Issue #11 owns trusted product identity and runtime tenant-isolation enforcement.

## Engineering workflow
Every implementation issue follows **TEST → RED → Source → GREEN → Coverage**:
1. Write behavior-focused tests before production code.
2. Run the tests and verify the expected RED state.
3. Implement the minimum production code required.
4. Run the relevant tests and verify GREEN.
5. Measure meaningful coverage; do not create artificial tests solely to increase percentages.

Each issue is implemented on a new `FEATURES/<descriptive-name>` branch created directly from `Develop`. Pull requests target `Develop`; integration into `main` follows the repository's `Develop` → `Main` process. Merge only after required GitHub Actions checks are GREEN. After merge, verify post-merge CI and remove the feature branch; preserve `main` and `Develop`.

### Issue #8 execution sequence
1. Consolidate the approved relational decisions in the authoritative Markdown documents, removing duplication and contradictions.
2. Synchronize the ODT companions from the definitive Markdown versions.
3. Review entity completeness, relationships, cardinalities, keys, constraints, indexes, temporal invariants and SaaS/On-Premises differences.
4. Derive implementation increments and behavior-focused tests from the reviewed model.
5. Begin implementation only through TEST → RED → Source → GREEN → Coverage. No production code is written before the relevant tests demonstrate RED.

## Delivery milestones
| Milestone | Focus | Exit gate |
|---|---|---|
| [M0 — Planning and Engineering Foundations](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/1) | Roadmap, repository workflows and engineering governance | Planning artifacts and baseline automation are established. |
| [M1 — Architecture and Deployment Model](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/2) | Hybrid architecture; Product, Deployment and Tenant boundaries | SaaS and On-Premises responsibilities, product subscriptions, shared/independent deployment models, version entitlement and availability boundaries are approved. |
| [M2 — Functional and Technical Design](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/3) | Tenant identity, lifecycle, business rules and technical responsibilities | Functional and technical specifications are approved. |
| [M3 — Relational Data Model](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/4) | Provider-neutral schema and provider parity analysis | Relational model and provider mapping are approved. |
| [M4 — HTTP, Security and Audit Contracts](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/5) | HTTP, authorization, tenant isolation, audit, errors and i18n | External and internal integration contracts are approved. |
| [M5 — Domain and Application Implementation](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/6) | Domain and application use cases using TDD | Approved business behavior is implemented and tested. |
| [M6 — Persistence and Provider Parity](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/7) | Database integration, migrations and three-provider tests | SQL Server, MySQL and PostgreSQL behavior is verified. |
| [M7 — Web API and Internationalization Integration](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/8) | HTTP endpoints, validation, OpenAPI and localization | API behavior matches approved contracts and is localized. |
| [M8 — Integration, Operations and Release Readiness](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/9) | SaaS/On-Premises integration, security and operations | Both deployment modes and release readiness are verified. |

## GitHub issue index
### M0 — Planning and Engineering Foundations
- [#1 Establish the Tenants project roadmap and delivery governance](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/1)
- [#2 Establish repository GitHub Actions workflows](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/2)
### M1 — Architecture and Deployment Model
- [#3 Define the hybrid SaaS and On-Premises architecture](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/3)
- [#4 Define product, deployment and tenant relationships](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/4)
### M2 — Functional and Technical Design
- [#5 Specify tenant identity, lifecycle and status rules](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/5)
- [#6 Specify tenant business rules and functional use cases](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/6)
- [#7 Define technical boundaries and component responsibilities](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/7)
### M3 — Relational Data Model
- [#8 Design the provider-neutral tenant relational model](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/8)
- [#9 Validate relational model parity across SQL Server, MySQL and PostgreSQL](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/9)
### M4 — HTTP, Security and Audit Contracts
- [#10 Define the Tenants HTTP API contract](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/10)
- [#11 Define authorization and tenant isolation contracts](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/11)
- [#12 Define audit, error and internationalization contracts](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/12)
### M5 — Domain and Application Implementation
- [#13 Implement tenant domain model and invariants with TDD](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/13)
- [#14 Implement tenant application use cases with TDD](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/14)
### M6 — Persistence and Provider Parity
- [#15 Implement Database integration and provider configuration](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/15)
- [#16 Implement SQL Server, MySQL and PostgreSQL migrations](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/16)
- [#17 Add provider integration tests and persistence verification](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/17)
### M7 — Web API and Internationalization Integration
- [#18 Implement HTTP endpoints and API validation](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/18)
- [#19 Integrate KUKULCAN internationalization service](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/19)
### M8 — Integration, Operations and Release Readiness
- [#20 Integrate SaaS and On-Premises tenant resolution](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/20)
- [#21 Complete security, operational readiness and release documentation](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/21)

## Dependency sequence
```text
M0 Planning and engineering foundations
  ↓
M1 Architecture and deployment model
  ↓
M2 Functional and technical design
  ↓
M3 Relational data model
  ↓
M4 HTTP, security and audit contracts
  ↓
M5 Domain and application implementation
  ↓
M6 Persistence and provider parity
  ↓
M7 Web API and internationalization integration
  ↓
M8 Integration, operations and release readiness
```

Some design work can be refined in parallel only when its prerequisites are stable. Implementation must not bypass the relevant design and contract exit gates.

## Core integrations
- `KUKULCAN.SharedKernel` — shared base types and primitives, consumed as a published NuGet package.
- `KUKULCAN.SharedKernel.Database` — database abstraction and persistence foundation, consumed as a published NuGet package; provider-specific drivers and migrations remain explicit in this solution.
- `KUKULCAN.SharedKernel.i18n` — independently hosted internationalization service. Confirm its HTTP contract or an officially published client package before implementing the integration.
- `KUKULCAN.SharedKernel.Auth` — user identity and authentication authority; Tenants must not duplicate it.
- `KUKULCAN.SharedKernel.HostAuth` — host authentication/context/authorization integration according to its approved contracts; Tenants must not invent a parallel identity or authorization authority.

## Planning and traceability
GitHub Milestones and Issues are the authoritative execution tracker. Every issue must belong to a milestone and include an objective, scope/tasks, dependencies, acceptance criteria and testing requirements. This repository does not use a GitHub Project as a substitute for milestone/issue traceability.

The roadmap is a maintained summary of the milestone sequence, not a replacement for detailed issue acceptance criteria. Update it when approved scope, dependencies or delivery gates change.

## Current status
- Initial .NET 10 Web API solution scaffold exists on `Develop`.
- Baseline project compilation has been verified locally.
- Domain, Application, Infrastructure and API integration tests are implemented. The full Release suite reports 104 passed and 3 opt-in provider tests skipped; all three provider tests passed separately against disposable SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4 databases.
- Issue #8: all 66 approved provider-neutral relational decisions and subsequent evidence-storage clarifications are consolidated in Markdown/ODT. Product/Deployment Domain, Application and initial Infrastructure persistence are implemented; Infrastructure includes durable audit sequencing, SaaS Deployment reservation, provider-specific binary collations, Serializable transactions and optimistic concurrency. Release build is clean; Infrastructure coverage is 87.42% line and 48.78% branch. Provider-specific migrations and remaining catalogue/evidence persistence remain pending.
- Product/Deployment business lifecycle and initial persistence are implemented. Remaining Tenant/evidence business aggregates and persistence, provider-specific migrations, production SaaS startup dependency check, authentication/authorization and business HTTP endpoints remain pending.
- The nine planning milestones and their issues define the next delivery sequence.
