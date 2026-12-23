# Quality, Testing and Operations

**Document version:** 1.0.2
**Status:** Engineering workflow and current Domain/Application/Infrastructure/API test evidence recorded; detailed operational policies remain pending M4/M8
**Last updated:** 2026-12-23

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-21 | Initial engineering and quality baseline. |
| 1.0.1 | 2026-12-21 | Consolidated test-layer responsibilities, CI requirements and approved availability constraints. |
| 1.0.2 | 2026-12-23 | Records completed Domain, Application, Infrastructure and API integration test results, three-provider validation, Infrastructure coverage and the explicit implementation limitations. |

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

The Product/Deployment implementation increment completed the following automated test suite:

| Test project | Passed |
|---|---:|
| Domain | 45 |
| Application | 26 |
| Infrastructure unit tests | 31 |
| API integration tests | 2 |
| **Full solution total** | **104 passed, 3 skipped** |

The three provider integration tests are opt-in and are skipped by the default full-solution run when their disposable-database connection environment variables are absent. They were run separately against disposable SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4 databases and passed. The tests verify persistence, canonical-code uniqueness and binary collation behavior, unique-constraint translation, audit sequence persistence, optimistic concurrency, SaaS Deployment reservation across lifecycle states and On-Premises Deployment cardinality.

The Infrastructure assembly coverage report records **87.42% line coverage and 48.78% branch coverage**. These figures apply only to KUKULCAN.SharedKernel.Tenants.Infrastructure; they are not whole-solution coverage. The Release build completed with zero warnings and zero errors.

Infrastructure test-only dependencies include EF Core InMemory 10.0.16 and EF Core SQLite 10.0.12, with coverlet.collector 10.1.1 for coverage collection. SQLite is used as a relational test provider; production provider validation remains against SQL Server, MySQL and PostgreSQL.

## Explicit implementation limitations

- No provider-specific migrations have been authored or applied. Startup migration and seeding are disabled; schema evolution remains a controlled operation.
- Persistence currently covers Product and Deployment, SaaS Deployment reservations, audit events and aggregate audit sequences. The remaining catalogue and evidence model is not implemented.
- Domain-event dispatch is not configured. The unit of work fails fast if a tracked entity emits domain events.
- Automatic EF Core retry strategies are disabled because the current unit of work uses explicit Serializable transactions.
- The API composition root registers Application and Infrastructure adapters. Business endpoints, production authentication/authorization and the SaaS startup dependency gate remain pending.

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
The solution now has tested Domain and Application lifecycle increments, initial Product/Deployment Infrastructure persistence, and API composition-root registration. The liveness endpoint and Infrastructure adapter registration are integration-tested. This does not imply that business endpoints, production authentication, provider migrations, remaining catalogue/evidence persistence or deployment-readiness behavior are complete.
