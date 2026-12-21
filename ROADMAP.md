# KUKULCAN.SharedKernel.Tenants — Project Roadmap

## Purpose

KUKULCAN.SharedKernel.Tenants is the tenant-management Web API for the KUKULCAN ecosystem. It provides the centralized tenant catalogue for SaaS deployments while preserving independent, locally managed single-tenant operation for On-Premises deployments.

## Non-negotiable deployment principles

- **SaaS:** tenant catalogue and tenant-management operations are provided by the centralized `KUKULCAN.SharedKernel.Tenants` service.
- **On-Premises:** one tenant is configured during installation and administered locally by the deployed application. On-Premises must not depend on the central Tenants service, Internet connectivity or a shared SaaS control plane for ordinary operation.
- Product identity, deployment identity and tenant identity are distinct concepts. Isolation between products and deployments must be explicit.
- Database behavior must remain consistent across SQL Server, MySQL and PostgreSQL.
- Externally visible human-readable messages must use the verified KUKULCAN internationalization service contract. Do not reference a NuGet package that is not actually published.

## Engineering workflow

Every implementation issue follows **TEST → RED → Source → GREEN → Coverage**:

1. Write behavior-focused tests before production code.
2. Run the tests and verify the expected RED state.
3. Implement the minimum production code required.
4. Run the relevant tests and verify GREEN.
5. Measure meaningful coverage; do not create artificial tests solely to increase percentages.

Each issue is implemented on a new `FEATURES/<descriptive-name>` branch created directly from `Develop`. Pull requests target `Develop`; integration into `main` follows the repository's `Develop` → `Main` process. Merge only after required GitHub Actions checks are GREEN. After merge, verify post-merge CI and remove the feature branch; preserve `main` and `Develop`.

## Delivery milestones

| Milestone | Focus | Exit gate |
|---|---|---|
| [M0 — Planning and Engineering Foundations](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/1) | Roadmap, repository workflows and engineering governance | Planning artifacts and baseline automation are established. |
| [M1 — Architecture and Deployment Model](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/milestone/2) | Hybrid architecture; Product, Deployment and Tenant boundaries | SaaS and On-Premises responsibilities and isolation are approved. |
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
- `KUKULCAN.SharedKernel.HostAuth` — authentication/authorization integration according to its approved contracts; Tenants must not invent a parallel identity or authorization authority.

## Planning and traceability

GitHub Milestones and Issues are the authoritative execution tracker. Every issue must belong to a milestone and include an objective, scope/tasks, dependencies, acceptance criteria and testing requirements. This repository does not use a GitHub Project as a substitute for milestone/issue traceability.

The roadmap is a maintained summary of the milestone sequence, not a replacement for detailed issue acceptance criteria. Update it when approved scope, dependencies or delivery gates change.

## Current status

- Initial .NET 10 Web API solution scaffold exists on `Develop`.
- Baseline project compilation has been verified locally.
- One API liveness integration test is present; the other test projects are structural placeholders and must not be treated as completed test coverage.
- No tenant business logic, persistence schema, provider migrations or business HTTP endpoints are implemented yet.
- The nine planning milestones and their issues define the next delivery sequence.
