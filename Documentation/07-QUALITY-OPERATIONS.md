# Quality, Testing and Operations

**Document version:** 1.0.0
**Status:** Engineering baseline; operational policies pending M8
**Last updated:** 2026-12-21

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
| Infrastructure tests | Persistence mapping, transactions and provider behavior |
| API integration tests | HTTP contract, validation, authentication and error behavior |
| Cross-provider tests | Equivalent behavior on SQL Server, MySQL and PostgreSQL |
| Deployment tests | SaaS and isolated On-Premises tenant resolution |

## CI and repository workflow
The repository includes CI, coverage and merged-branch cleanup workflows. Feature work branches from Develop, pull requests target Develop, and promotion to main follows the repository process. Required Actions checks must be GREEN before merge.

## Operational requirements to define
Health/readiness semantics; structured logging and correlation identifiers; metrics and audit observability; secret and configuration management; backup, restore and migration procedures; rate limits, timeouts and resilience policies; incident response and supported upgrade policy.

## Current baseline
The scaffold includes a liveness endpoint and one API integration test. Other test projects are structural placeholders. No tenant business behavior, provider parity or production readiness is implied by the existence of CI workflows.
