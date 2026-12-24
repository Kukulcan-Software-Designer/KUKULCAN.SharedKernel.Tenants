# Quality, Testing and Operations

**Document version:** 1.0.9
**Status:** Engineering workflow and latest Domain/Application/Infrastructure/API evidence recorded through transactional suspension/reactivation; 222 passing tests, 9 opt-in provider skips, Domain coverage 98.3% line / 97.0% branch and fail-closed external integration boundaries documented; detailed operational policies remain pending M4/M8
**Last updated:** 2026-12-24

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-21 | Initial engineering and quality baseline. |
| 1.0.1 | 2026-12-21 | Consolidated test-layer responsibilities, CI requirements and approved availability constraints. |
| 1.0.2 | 2026-12-23 | Records completed Domain, Application, Infrastructure and API integration test results, three-provider validation, Infrastructure coverage and the explicit implementation limitations. |
| 1.0.3 | 2026-12-23 | Updates the verified suite for Tenant profile/SaaS lifecycle and TenantLegalIdentity version history; records current Domain/Infrastructure coverage and disposable SQL Server, PostgreSQL and MySQL legal-identity integration results. |
| 1.0.4 | 2026-12-23 | Records the 142-test Release suite, updated Domain/Infrastructure coverage and regression coverage for order-independent legal identity current-version selection. |
| 1.0.5 | 2026-12-23 | Records the 145-test Release suite after provider-aware Tenants schema mapping and the three migration design-time factories; updates Domain and Infrastructure coverage. |
| 1.0.6 | 2026-12-24 | Records the 181-pass Release suite after TenantLocation persistence, nine opt-in provider skips, updated Domain coverage and the fact that full Infrastructure coverage has not been recalculated after the location increment. |
| 1.0.7 | 2026-12-24 | Records the RED/GREEN regression test that prevents direct Suspended-to-Active mutation, the latest 181-pass Release suite, nine opt-in provider skips and Domain coverage of 98.10% line / 97.14% branch. |
| 1.0.8 | 2026-12-24 | Records the reactivation request/review/authorization/execution slice, fail-closed Auth/eligibility adapters, 209 passing Release tests, nine provider skips and Domain coverage of 98.34% line / 97.00% branch. |
| 1.0.9 | 2026-12-24 | Records transactional suspension/reactivation commands, cause/evidence verification, fresh blocker checks, 222 passing Release tests, nine opt-in provider skips and Domain coverage of 98.3% line / 97.0% branch. |

## Required engineering workflow
TEST → RED → Source → GREEN → Coverage

1. Write behavior-focused tests before production code.
2. Run them and verify the expected RED result.
3. Implement the smallest production change that satisfies the tests.
4. Run relevant tests and verify GREEN.
5. Measure meaningful coverage; do not add artificial tests only to increase a percentage.

## Test layers
| Layer | Main verification |
|---|---|
| Domain unit tests | Invariants, lifecycle transitions and value rules |
| Application unit tests | Use cases, authorization decisions and orchestration |
| Infrastructure tests | Persistence mapping, transactions, audit sequencing, concurrency and provider behavior |
| API integration tests | Host composition, dependency registration and HTTP liveness; business HTTP contracts remain pending |
| Cross-provider tests | Equivalent persistence, uniqueness/collation, audit and concurrency behavior on SQL Server, MySQL and PostgreSQL |
| Deployment tests | SaaS startup dependency gate and runtime outage behavior; isolated On-Premises tenant resolution |

## Verified implementation increment — Issue #8

The latest verified Release suite after the suspension/reactivation increment completed with the following results:

| Test project | Passed | Skipped |
|---|---:|---:|
| Domain unit tests | 100 | 0 |
| Application unit tests | 39 | 0 |
| Infrastructure unit tests | 81 | 9 |
| API integration tests | 2 | 0 |
| **Full solution total** | **222** | **9** |

Nine provider integration cases are opt-in and are skipped by the default full-solution run when their disposable-database connection environment variables are absent. They cover Product/Deployment, TenantLegalIdentity and TenantLocation persistence on SQL Server, PostgreSQL and MySQL. Earlier disposable-provider runs passed Product/Deployment and TenantLegalIdentity integration against all three engines; TenantLocation provider integration was skipped in the latest run because its connection variables were absent. Provider model/schema generation tests for TenantLocation passed for all three engines. SQLite regression tests verify location-version persistence, current Main/Legal uniqueness, purpose history, address/time-zone/calendar-reference snapshots and current-version selection independent of EF Core navigation materialization order.

The latest Domain unit-test report after the suspension/reactivation increment records **98.3% line coverage and 97.0% branch coverage**. The previously recorded Infrastructure assembly coverage of **91.46% line and 52.12% branch** predates TenantLocation and has not been recalculated; it must not be treated as the current post-location measurement. The three new TenantLocation EF configurations previously measured 100% line and branch coverage, which is limited to those configurations. The Release build completed with zero warnings and zero errors.

Infrastructure test-only dependencies include EF Core InMemory 10.0.16 and EF Core SQLite 10.0.12, with coverlet.collector 10.1.1 for coverage collection. SQLite is used as a relational test provider; production provider validation remains against SQL Server, MySQL and PostgreSQL.

## Explicit implementation limitations

- No provider-specific migrations have been authored or applied. Provider-specific design-time context factories are implemented. SQL Server and PostgreSQL use schema `Tenants`; MySQL leaves EF schema metadata unset and uses the configured database, matching the i18n implementation. Startup migration and seeding are disabled; schema evolution remains a controlled operation.
- Persistence covers Product/Deployment, Tenant profile and SaaS lifecycle, TenantLegalIdentity/version, TenantLocation/version/purpose, SaaS Deployment reservations, audit events/sequences, TenantSuspension, TenantReactivationRequest and their evidence. Application handlers implement transactional suspension-record creation, request submission, evidence attachment, KUKULCAN review with authoritative cause/evidence verification, independent authorization/rejection and execution with fresh cause/evidence/incident/legal/security checks and atomic audit. The default authorization adapter denies all operations; the default evidence verifier returns invalid and the default eligibility adapter throws until authoritative sources are registered. The broader suspension request/approval workflow and trusted business HTTP endpoints remain pending. TenantLocation still lacks its specified history/calendar lookup indexes and calendar FK; On-Premises exactly-one-Tenant/protected DeploymentTenant and polymorphic AuditEvent aggregate/ActorType validation remain pending.
- Domain-event dispatch is not configured. The unit of work fails fast if a tracked entity emits domain events.
- Automatic EF Core retry strategies are disabled because the current unit of work uses explicit Serializable transactions.
- The API composition root registers Application and Infrastructure adapters, including fail-closed defaults for suspension/reactivation authorization, evidence verification and eligibility. Trusted business HTTP endpoints, production Auth/HostAuth permission integration, authoritative evidence and incident/legal/security sources and the SaaS startup dependency gate remain pending.

## CI and repository workflow
The repository includes CI, coverage and merged-branch cleanup workflows. Feature work branches from Develop, pull requests target Develop, and promotion to main follows the repository process. Required Actions checks must be GREEN before merge.

## Approved availability requirements
- A SaaS host must verify the central Tenants service before completing startup. If Tenants is unavailable, startup must not complete, the application must not be enabled, and an error screen must identify the unavailable service.
- This is a startup dependency gate, not merely a readiness warning for an already enabled application.
- If Tenants becomes unavailable after successful startup, the approved runtime fail-safe policy applies: operations requiring central tenant resolution/validation fail safely; unrelated operations may continue only if isolation, security and consistency remain intact.
- On-Premises startup and ordinary operation do not depend on central Tenants or Internet availability.

The exact startup probe, timeout/retry policy, health/readiness representation, user-facing error key and runtime status mapping remain open technical/operational work.

## Operational requirements to define
Health/readiness semantics; structured logging and correlation identifiers; metrics and audit observability; secret and configuration management; backup, restore and migration procedures; rate limits, timeouts and resilience policies; incident response and supported upgrade policy. These details must preserve the approved startup gate and runtime fail-safe behavior.

## Current baseline
The solution has tested Product/Deployment lifecycle, Tenant profile/SaaS lifecycle (created atomically with SaaS Tenant aggregates), TenantLegalIdentity version history and TenantLocation version/purpose persistence, initial provider-neutral Infrastructure mappings and API composition-root registration. Legal identity current-identifier uniqueness, historical reuse, optimistic concurrency and actor snapshots are tested in SQLite and have passed the three disposable provider databases. TenantLocation provider-model/schema generation passed for SQL Server, PostgreSQL and MySQL; its disposable-provider persistence cases were skipped in the latest run because connection variables were absent. This does not imply that TenantLocation Application use cases, business endpoints, production authentication, provider migrations, remaining catalogue/evidence persistence or deployment-readiness behavior are complete.
