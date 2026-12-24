# Changelog

All notable changes to **KUKULCAN.SharedKernel.Tenants** will be documented in this file.

The format of this document follows the principles of **Keep a Changelog** and the project adheres to **Semantic Versioning 2.0.0**.

- Keep a Changelog: https://keepachangelog.com/en/1.1.0/
- Semantic Versioning: https://semver.org/

---

# Versioning Policy

This project uses the following versioning strategy:

- **Major** versions introduce incompatible API changes.
- **Minor** versions introduce new features while preserving backward compatibility.
- **Patch** versions contain only backward-compatible bug fixes.

Pre-release versions are identified using the Semantic Versioning specification.

Examples:

```
1.0.0-alpha1
1.0.0
1.0.0-rc1
1.0.0
```

---

# Types of Changes

This changelog classifies modifications using the following categories.

## Added

- **SaaS suspension and complete reactivation procedure — Issue #8:** added `SuspendSaaSTenantCommand` to persist an immutable, evidence-backed suspension and change the SaaS lifecycle in the same serializable transaction as both audit records. Completed the Application path for request submission bound to the exact Tenant/suspension, evidence supplementation while awaiting information, explicit KUKULCAN review, independent authorization/rejection and guarded execution. Added an authoritative evidence-verification port: approval requires verified cause resolution and valid evidence references, and execution repeats that verification immediately before reactivation. Execution also obtains fresh incident, legal/administrative and security blocker state; unresolved cause, invalid evidence or any blocker leaves the Tenant Suspended and closes the request as NotExecutable. The request, lifecycle transition and audit events are committed atomically. Default Auth permission denies, evidence verification returns invalid, and eligibility throws until authoritative production adapters are registered. Trusted HTTP endpoints and the broader suspension request/approval workflow remain pending. Added Application and Domain regression tests; the latest full Release suite reports 222 passed and 9 opt-in provider integration tests skipped. Domain coverage is 98.3% line / 97.0% branch. Updated Markdown status documents and ROADMAP; ODT synchronization awaits Markdown approval. No migrations, commits, pushes or GitHub operations were performed.

- Updated the Architecture document to 1.0.25, Technical Boundaries to 1.0.7, Data Model and Persistence to 1.0.20, Quality/Testing/Operations to 1.0.5, Provider-Neutral Tenant Relational Model to 1.0.24 and documentation baseline to 1.0.31. ODT companions remain pending until Markdown review is complete.
- **Issue #8 — Provider-aware database schema and migration design-time setup:** configured schema `Tenants` for SQL Server and PostgreSQL; matched the i18n MySQL convention by leaving EF schema metadata unset and using the database selected by the connection string. Added provider-specific design-time factories for MySQL, PostgreSQL and SQL Server, all resolving `TenantsDbContext` through `AddTenantsInfrastructure` and `KUKULCAN.SharedKernel.Database`; added all three migration assembly references and the EF Core Design tooling dependency to the API host, matching i18n. Added RED/GREEN schema-model coverage. The complete Release suite now reports 145 passed and 6 opt-in provider cases skipped; Domain coverage is 98.10% line/97.14% branch and Infrastructure coverage is 91.46% line/52.12% branch. All three migration projects build with zero warnings and errors. No migration files were generated or applied.
- **Issue #8 — Tenant legal identity and version history:** made SaaS Tenant creation atomically create its separate lifecycle record while On-Premises Tenant creation has no lifecycle row; added stable `TenantLegalIdentity` aggregates and immutable `TenantLegalIdentityVersion` records with jurisdiction-aware normalization, original-value preservation, validity periods, source/evidence references, immutable actor snapshots, optimistic concurrency and current-identifier uniqueness. A regression test exposed and fixed reliance on EF Core navigation order when selecting the current version; the aggregate now resolves it by open-ended validity and returns history in VersionNumber order. Added the Application repository port, EF Core mappings/repository and Domain, SQLite persistence and provider-model tests. Verified disposable integration tests against SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4 (3/3 legal-identity provider cases). The Release solution suite passes 142 tests with 6 opt-in provider cases skipped; Domain coverage is 98.40% line/97.14% branch and Infrastructure coverage is 90.58% line/51.08% branch. No migrations were created or applied.
New features.

## Changed

Changes to existing functionality.

- **Approved documentation synchronization and Tenant reactivation guard:** synchronized the six approved ODT companions (Architecture, Functional Model, Data Model and Persistence, Quality/Testing/Operations, Technical Boundaries and Provider-Neutral Tenant Relational Model) with their Markdown versions, updating cover metadata, revision histories, contents, document/version headers and live Arabic page-number footers. Then followed TEST → RED → Source → GREEN: a regression assertion first failed because SaaSTenantLifecycle.Activate() accepted Suspended, then the Domain method was restricted to PendingActivation and the test passed. The full Release suite reports 181 passed and 9 opt-in provider tests skipped; Domain coverage is 98.10% line / 97.14% branch. The direct transition bypass is closed, but the complete reactivation request, KUKULCAN review, independent authorization, execution-time blocker revalidation and lifecycle audit use cases remain pending. Updated Functional Model to 1.0.22, Data Model and Persistence to 1.0.24, Quality/Testing/Operations to 1.0.7, Technical Boundaries to 1.0.12, Provider-Neutral Tenant Relational Model to 1.0.33, Architecture to 1.0.31 and documentation baseline to 1.0.39. No migrations, commits, pushes or GitHub operations were performed.

- **Issue #8 — Tenant lifecycle implementation-boundary review:** reconciled the latest Tenant profile/SaaS lifecycle code with the approved Issue #5 procedures. Tenant identity/profile persistence and low-level lifecycle state transitions exist, but activation, suspension, reactivation and archival request/review/authorization workflows and lifecycle audit orchestration are not implemented. `SaaSTenantLifecycle.Activate()` currently permits a direct Suspended-to-Active transition without the required reactivation request, independent KUKULCAN authorization or blocker revalidation; this is documented as a pending implementation gap and the approved rules remain unchanged. Updated Functional Model to 1.0.21, Data Model and Persistence to 1.0.23, Technical Boundaries to 1.0.11, Provider-Neutral Tenant Relational Model to 1.0.32, Architecture to 1.0.30 and documentation baseline to 1.0.38. No source code, tests, migrations, ODTs or GitHub operations were changed.

- **Issue #8 — Follow-up code/documentation consistency review:** reran the full Release solution suite (181 passed, 9 opt-in provider integration cases skipped) and rechecked the Domain, Application, Infrastructure mappings, repositories and tests against the consolidated relational model. Corrected stale Functional Model statements that still described Product/Deployment persistence as pending and that omitted the implemented TenantLegalIdentity repository adapter. Clarified in the main relational specification and Architecture delivery status that TenantLocation Domain/EF persistence exists, while its repository/use cases remain pending. Updated Functional Model to 1.0.20, Provider-Neutral Tenant Relational Model to 1.0.31, Architecture to 1.0.29 and documentation baseline to 1.0.37. Updated ROADMAP accordingly. No production code, tests, migrations, ODTs or GitHub operations were changed.

- **Issue #8 — Code/documentation reconciliation after TenantLocation persistence:** reviewed the existing Domain, Application, Infrastructure mappings and tests against the consolidated relational model. Updated the relational model to 1.0.30, Functional Model to 1.0.19, Technical Boundaries to 1.0.10, Data Model and Persistence to 1.0.22, Quality/Testing/Operations to 1.0.6, Architecture to 1.0.28 and documentation baseline to 1.0.36. Documented TenantLocation/version/purpose persistence and the `SaaSDeploymentReservation` implementation mechanism. Recorded the missing `(TenantId, ValidFromUtc)` location-history index, pending `TerritorialCalendarVersionId` lookup index/FK, unimplemented On-Premises exactly-one-Tenant/protected DeploymentTenant enforcement, and outstanding polymorphic AuditEvent aggregate/ActorType validation without weakening the approved requirements. Refreshed Release verification to 181 passed and 9 skipped; Domain coverage after TenantLocation is 97.26% line/96.56% branch, while full Infrastructure coverage has not been recalculated since the location increment. Updated the Functional Model status to distinguish implemented TenantLocation Domain/persistence from pending location use cases and TerritorialCalendar/resolver/grace runtime behavior. No production code, tests, migrations, ODTs or GitHub operations were changed in this documentation reconciliation.

## Deprecated

Features scheduled for removal.

## Removed

Features removed from the framework.

## Fixed

Bug fixes.

## Security

Security improvements.

---

# [Unreleased]

## Added

- **SaaS Tenant reactivation workflow slice:** added immutable `TenantSuspension`, `TenantReactivationRequest` and evidence references; enforced ordinary and critical-isolation evidence requirements; added submission, evidence attachment, KUKULCAN review, independent authorization/rejection and execution commands; persisted exact Tenant/suspension relationships and request evidence; added one-open-request-per-Tenant uniqueness with provider-compatible SQL Server filtering and PostgreSQL/MySQL NULL semantics; revalidated blockers inside the unit-of-work transaction and committed request/Tenant state plus audit atomically. Domain direct authorization/execution methods are internal to the trusted Application assembly. Default Auth permission integration denies all and default eligibility integration throws until authoritative adapters are configured. Suspension-record creation/approval, production Auth/eligibility adapters and HTTP endpoints remain pending. The full Release suite reports 209 passed and 9 opt-in provider cases skipped; Domain coverage is 98.34% line / 97.00% branch. No migrations, commits, pushes or GitHub operations were performed.

- **Issue #8 — Product and Deployment publication lifecycle:** added Domain aggregates with Draft/Active/Inactive states, explicit publication, post-publication business-code immutability, immutable Deployment product/profile identity, lifecycle version increments and guarded deactivation/reactivation. Added RED/GREEN lifecycle and canonical-code tests.
- **Issue #8 — Domain source organization:** moved Product and Deployment aggregate entities to `Domain/Entities/Products` and `Domain/Entities/Deployments`; placed their code value objects under `Domain/ValueObjects` and lifecycle/profile enums under `Domain/Enums`, following the i18n Domain separation. Updated namespaces and test imports.
- Updated Technical Boundaries document to version 1.0.2 with the Domain folder/namespace convention; synchronized its ODT companion.
- **Issue #8 — Product/Deployment Application lifecycle:** implemented create, publish, deactivate and reactivate commands for Product and Deployment; added transactional command orchestration, repository/unit-of-work/audit-writer ports, immutable actor snapshots, audit-event drafts, expected-version validation, optimistic-concurrency result translation and cross-aggregate lifecycle checks. Product deactivation is rejected while any associated Deployment is Active. Added unit tests for command behavior, audit metadata, transaction ordering, rollback and handler registration.
- Updated Functional Model, Data Model and Persistence, Technical Boundaries, Provider-Neutral Relational Model and Architecture documentation to distinguish implemented Domain/Application behavior from pending Infrastructure adapters, persistent audit, database enforcement, migrations and API integration.

- **Issue #6 — SaaS catalogue search matching:** defined partial matching for legal names, exact matching after jurisdiction-aware normalization for legal identifiers, and AND as the default combination of multiple criteria; OR applies only when explicitly requested.
- Updated the Functional Model Markdown and ODT pair to version 1.0.10 to specify the default AND behavior.
- Updated the Functional Model Markdown and ODT pair to version 1.0.9; the search remains read-only and does not resolve or merge candidate records.
- **Issue #6 — SaaS Tenant discovery and consultation:** added separate administrative use cases for central-catalogue search by company legal name and legal identifiers, and individual Tenant consultation by immutable TenantId. Both are read-only and define actors, preconditions, main flow, invariants, empty/multiple-match outcomes, invalid input, unknown TenantId, authorization and catalogue-availability failures.
- Updated the Functional Model Markdown and ODT pair to version 1.0.8, including matching revision history and document header. The new use cases do not define HTTP routes, DTOs, technical permissions or implementation contracts.
- **Issue #6 — SaaS Tenant registration:** documented approved decisions 1–7 for company self-registration and KUKULCAN-assisted registration, company responsibility for supplied data, documentary evidence, incomplete dossiers, shared completion by authorized KUKULCAN personnel and the company, secure company access, continuous read-only consultation of dossier status and observations, and product-selector eligibility requiring an Active Tenant plus an effective Tenant–Product contract including applicable grace.
- Added the assisted-registration use case with actors, preconditions, main flow, results, invariants and incomplete/exceptional outcomes. Activation and identity requirements remain governed by Issue #5.
- Added SaaS Tenant administration use cases for identity maintenance, suspected-duplicate review, activation, suspension, reactivation, archival and legal-capacity/representation cases. Added On-Premises single-Tenant installation and local-administration procedures.
- Added functional validation, conflict/concurrency, missing-resource, dependency-outage and recovery scenarios, while leaving HTTP status codes, response envelopes and authorization scopes to their downstream contracts.

- Work in progress.

### FEATURES — M02
- **Decision traceability:** explicitly labelled identity-dossier access, confidentiality and handling as approved Decision 117; mapped its purpose-limited access, role-based minimization, restricted evidence exposure, sensitive-access audit, lawful third-party transmission, privacy rights and independent security-case controls to TEN-DOS-036–040.
- **Decision traceability:** explicitly labelled the identity-data retention matrix as approved Decision 118; mapped the eight retention categories and their category-specific legal bases, absence of arbitrary universal periods, protection of mandatory-retention records, non-deletion on contract termination/Archived status, lawful erasure/anonymization and verifiable disposition to TEN-RET-001–040.
- **Decision traceability:** explicitly labelled loss or modification of legal capacity as approved Decision 115; added TEN-DOS-079–089 for dedicated administrative cases, evidence-based legal assessment, legal succession, representation, scoped operational restrictions, preservation of obligations and independent archival controls.
- **Decision traceability:** explicitly labelled identity-data quality and coherence as approved Decision 116; added TEN-DOS-090–099 for jurisdictional validation, original and normalized identifiers, official legal names, country-specific addresses, legal date semantics, cross-field coherence, correction history, review flags and versioned validation rules.

- **Issue #5 — Tenant identity and lifecycle:** consolidated approved decisions 1–129 covering Tenant identity and uniqueness, SaaS lifecycle states and transitions, activation, suspension, reactivation, archival, administrative situations, identity verification, legal-entity changes, historical integrity, retention and disposition.
- **Activation:** documented the complete request, review, authorization, execution, rejection/withdrawal and notification procedure, including separation of duties and independence from product contracting.
- **Lifecycle:** documented the complete permitted transition matrix and the rules for ordinary/automatic suspension, reactivation and irreversible archival.
- **Identity dossier:** documented minimum and jurisdiction-specific legal identity requirements, documentary evidence, pending information, activation blockers, verification, updates, legal-capacity changes, data quality and confidentiality.
- **Decision traceability:** explicitly labelled documentary evidence as approved Decision 110 and pending-information handling as approved Decision 111 in the consolidated specification; both decisions are mapped to their existing requirement IDs.
- **Decision traceability:** explicitly labelled activation blockers and activation data classification as approved Decision 112; added individually traceable requirements TEN-DOS-061–077 covering each blocker, essential/conditionally essential/complementary data, non-applicability, external verification, jurisdictional rules and data minimization.
- **Decision traceability:** explicitly labelled identity-data updates as approved Decision 113 and periodic identity verification as approved Decision 114; added TEN-DOS-078 to guarantee reconstruction of the legal identity applicable at any historical instant. Existing TEN-DOS-019–031 are mapped to the approved decision sections.
- **Retention:** documented retention categories, legal identity history, administrative cases, evidence, personal data, audit, derived data, Legal Hold, controlled disposition, policy review and closure.

### FEATURES — M03

- **Issue #8 — Territorial calendar and location consistency design refinement:** defined an Application-owned `ITerritoryResolver` contract backed by authoritative territorial reference data, exact canonical matching of jurisdiction/scope/territory, fail-closed resolution and audit provenance; clarified that new current location-version assignments require the latest Published version of an Active calendar while existing references remain immutable snapshots after supersession/deactivation; replaced the obsolete LocationType index with TenantLocation, TenantLocationVersion and TenantLocationVersionPurpose indexes. Updated the relational model to 1.0.28, Functional Model to 1.0.17, Technical Boundaries to 1.0.8, Architecture to 1.0.26 and documentation baseline to 1.0.33. Markdown only; awaiting holistic review and approval. No code, tests, migrations, ODTs or GitHub operations were performed.

- **Issue #8 — Territorial calendar, grace calculation and adoption rules consolidated:** specified that each territorial calendar version contains its complete effective national-and-territorial holiday set without runtime inheritance; grace uses the assigned version's non-empty configurable working week and date overrides and rejects missing calendar assignments; `ITerritoryResolver` returns the complete canonical country/jurisdiction/region/province/municipality hierarchy with exact parent-child relationships and source/version; first publication is permitted while a calendar is Inactive only as a one-time initialization exception; every new `TenantLocationVersion` that carries a calendar adopts the latest Published version of an Active compatible calendar while older snapshots retain exact references; `TerritorialCalendarVersion.Version` controls and increments for every Draft day mutation; and the duplicate calendar-day range index is removed because the unique `(TerritorialCalendarVersionId, CalendarDate)` index supports both uniqueness and range lookup. Updated relational model to 1.0.29, Functional Model to 1.0.18, Technical Boundaries to 1.0.9, Data Model and Persistence to 1.0.21, Architecture to 1.0.27 and documentation baseline to 1.0.34. Markdown consolidated for holistic review; no calendar code, tests, migrations, ODT synchronization or GitHub operations were performed.

- **Issue #8 — TenantLocation address and territorial context:** completed the approved location-version payload with immutable `TenantLocationAddress` (country, administrative area, locality, dependent locality, postal code and three address lines), required IANA TZDB `TimeZoneId` and nullable `Guid? TerritorialCalendarVersionId`. Changes create a new temporal version and preserve historical address/time-zone/calendar-reference snapshots. Added Domain validation tests, SQLite round-trip persistence tests, relational-model tests and SQL Server/PostgreSQL/MySQL provider schema/round-trip cases. Confirmed RED before implementation; current Domain suite passes 81 tests, Infrastructure passes 72 with 9 opt-in provider cases skipped, Application 26 and API Integration 2. Domain coverage is 97.26% line/96.56% branch; the address value object is 96.96%/91.66% and the location-version entity 93.65%/90.90%. All three location EF configurations have 100% line/branch coverage in the Infrastructure run. The nullable calendar identifier remains a scalar until the TerritorialCalendarVersion aggregate is implemented; no placeholder entity or migration was added.
- Issue #8 — Initial Infrastructure persistence increment: implemented TenantsDbContext on KUKULCAN.SharedKernel.Database, Product/Deployment EF Core mappings and repositories, durable SaaS Deployment reservations, append-only audit records and transactional aggregate sequence allocation. Added provider-specific binary collations for canonical business-code uniqueness, optimistic concurrency, Serializable unit-of-work transactions and provider unique-constraint translation for SQL Server, PostgreSQL and MySQL.
- Provider validation: exercised persistence, uniqueness/collation parity, audit sequencing, optimistic concurrency, SaaS Deployment reservation and On-Premises cardinality against disposable SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4 databases. No migrations were created or applied; startup migration and seeding remain disabled.
- Infrastructure quality: Infrastructure unit tests report 87.42% line coverage and 48.78% branch coverage. Domain-event dispatch remains explicitly unsupported and fails fast if an entity with domain events is tracked; automatic EF retry strategies are disabled for the explicit Serializable transaction implementation.
- Full Release verification: 104 tests passed and 3 opt-in provider tests were skipped by the default run; all three passed separately against disposable SQL Server 2022 CU14, PostgreSQL 16 and MySQL 8.4 databases. Release build completed with 0 warnings and 0 errors.
- Infrastructure test dependencies: added centrally managed EF Core InMemory 10.0.16 and EF Core SQLite 10.0.12 test packages; Infrastructure tests also use coverlet.collector 10.1.1 for coverage collection.
- Updated Functional Model to 1.0.16, Quality/Testing/Operations to 1.0.2, Architecture to 1.0.22, Technical Boundaries to 1.0.4, Data Model and Persistence to 1.0.17, Provider-Neutral Tenant Relational Model to 1.0.20 and documentation baseline to 1.0.28. Synchronized the six affected ODT companions after Markdown review.

- **Issue #8 — Provider-neutral tenant relational model:** consolidated all 66 numbered approved decisions and the subsequent approved clarifications on initial-registration evidence storage and conditional ContractPeriod calendar references into Documentation/API_GUIDELINES/09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md. Evidence storage operations may exist before Tenant creation under RegistrationReference; approval atomically creates/links the Tenant, assigns TenantId to related operations and preserves RegistrationReference as immutable provenance. Every ContractPeriod retains a mandatory TenantLocationVersion reference; TerritorialCalendarVersionId is mandatory for grace periods and null for ordinary contractual periods. The specification also covers SaaS/On-Premises catalogue isolation; Product, Deployment, Tenant and operational/commercial relationships; UUID/GUID keys; legal identity and location versioning; territorial calendar versions; audit; requests and evidence; retention/disposal; external storage operations, migration and replicas; temporal integrity, concurrency, indexes and provider parity.
- Fixed the provider-neutral maximum length at 64 characters for ProductCode, DeploymentCode, CalendarCode and PolicyCode; the same limit is required across SQL Server, MySQL and PostgreSQL.
- Integrated the approved initial-registration evidence-storage clarification into the relational, functional, persistence and architecture Markdown documents; updated the documentation index and changelog. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved ContractPeriod calendar-reference rule into the relational model: TenantLocationVersion remains mandatory for every period; TerritorialCalendarVersionId is required only when PeriodType is Grace and must be null when PeriodType is Ordinary. Updated the relational specification revision to 1.0.6.
- Integrated the approved ActorReference persistence rule: AuditEvent, request, evidence and transition records persist ActorType, ActorId, ActorSource and optional DisplayReference as an immutable snapshot; no user table or external identity foreign key is introduced. Updated the relational specification to 1.0.7, Data Model and Persistence to 1.0.4, Architecture to 1.0.10 and the documentation baseline to 1.0.13. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved evidence-retention policy versioning rule: EvidenceRetentionPolicy is the stable identity and EvidenceRetentionPolicyVersion stores immutable, independently identified rule sets; exceptions and evaluations reference exact versions. Updated the relational specification to 1.0.8, Data Model and Persistence to 1.0.5, Architecture to 1.0.11 and the documentation baseline to 1.0.14. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved primary evidence-storage location rule: TenantEvidenceVersion.PrimaryStorageLocationId is nullable only until a verified primary copy exists and is required once the evidence version is available. Replicas remain separate and cannot share the primary location; migrations and replica promotion update the primary reference only after hash verification, transactionally and with audit/concurrency controls. Updated the relational specification to 1.0.9, Data Model and Persistence to 1.0.6, Architecture to 1.0.12 and the documentation baseline to 1.0.15. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved EvidenceStorageOperation destination reference: every operation has a required EvidenceStorageLocationId FK to the exact same-catalogue logical destination, while StorageProviderCode and StorageLocationCode remain immutable operation-time snapshots. Added the destination/status lookup index and updated the relational specification to 1.0.10, Data Model and Persistence to 1.0.7, Architecture to 1.0.13 and the documentation baseline to 1.0.16. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved disposal execution linkage: EvidenceDisposalExecution now has a required unique FK to the exact EvidenceStorageOperation of type Dispose; a composite candidate key/FK or equivalent provider constraint guarantees that operation and execution target the same TenantEvidenceVersion. Retries reuse the durable operation/execution identity idempotently. Updated the relational specification to 1.0.11, Data Model and Persistence to 1.0.8, Architecture to 1.0.14 and the documentation baseline to 1.0.17. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved migration-operation linkage: EvidenceStorageMigration now has required references to its exact Upload/copy and Verify EvidenceStorageOperation records. Composite candidate keys/FKs or equivalent provider constraints guarantee both operations target the migration's exact TenantEvidenceVersion and TargetStorageLocationId and have the required operation types. Updated the relational specification to 1.0.12, Data Model and Persistence to 1.0.9, Architecture to 1.0.15 and the documentation baseline to 1.0.18. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved replica-operation linkage: EvidenceStorageReplica now has required references to its exact Upload/copy and Verify EvidenceStorageOperation records. Composite candidate keys/FKs or equivalent provider constraints guarantee both operations target the replica's exact TenantEvidenceVersion and EvidenceStorageLocationId and have the required operation types; each operation reference is unique to one replica. Updated the relational specification to 1.0.13, Data Model and Persistence to 1.0.10, Architecture to 1.0.16 and the documentation baseline to 1.0.19. ODT synchronization remains deferred until the Markdown is finally approved.
- Integrated the approved physical-copy disposal model: each EvidenceDisposalAuthorization covers all extant copies, including historical migration sources, through immutable append-only EvidenceDisposalTarget records. New copy/replica-creation/migration operations are blocked from request until the authorization is Rejected, Executed or Revoked; unresolved prior operations must be reconciled before approval; newly discovered copies append targets and suspend execution until reconciliation completes. Each target has one exact Dispose execution/operation, partial successes remain recorded, and authorization completes only when every inventoried target succeeds. Updated relational model to 1.0.14, Data Model and Persistence to 1.0.11, Architecture to 1.0.17 and documentation baseline to 1.0.20. ODT synchronization remains deferred until the Markdown is finally approved.
- Refined the approved physical-copy disposal constraints: only one Pending/Approved authorization may exist per evidence version; EvidenceStorageOperation requires EvidenceDisposalTargetId exactly for Dispose operations; composite candidate keys enforce target, evidence-version and location consistency through execution. Target identity/captured-copy fields remain immutable while audited progress can advance. Updated relational model to 1.0.15, Data Model and Persistence to 1.0.12, Architecture to 1.0.18 and documentation baseline to 1.0.21. ODT synchronization remains deferred until the Markdown is finally approved.
- Completed the provider-neutral integrity review for physical-copy disposal: EvidenceDisposalTarget now has an explicit composite FK to its authorization/evidence version; filtered/partial or equivalent conditional uniqueness is required for one active authorization per evidence version and one Dispose operation per target, without restricting null target references on Upload/Verify. Updated relational model to 1.0.16, Data Model and Persistence to 1.0.13, Architecture to 1.0.19 and documentation baseline to 1.0.22. ODT synchronization remains deferred until the Markdown is finally approved.
- Updated Data Model and Persistence to version 1.0.2, Architecture to version 1.0.8, Functional Model to version 1.0.12 and Tenant Identity/Lifecycle to version 1.0.6; reconciled Issue #8/#9 ownership references across the documentation set.
- Synchronized the ODT companions for Architecture (1.0.8), Functional Model (1.0.12), Tenant Identity/Lifecycle (1.0.6) and Data Model and Persistence (1.0.2); created the new relational-model ODT (1.0.4) with cover, revision history, refreshed unnumbered table of contents, document/version header and page numbering. Validated ODT package/XML integrity and LibreOffice PDF rendering.
- Refined the relational specification to explicitly enforce one SaaS Deployment per Product, persist ProductId on DeploymentTenant for composite Tenant/Product/Deployment/contract integrity, and prohibit overlapping ContractPeriods across all contracts for the same Tenant/Product pair.
- Aligned ContractPeriod UTC boundaries with the approved Tenant-local natural-date semantics and retained the applicable TenantLocationVersion and TerritorialCalendarVersion for historical reconstruction.
- Provider-specific DDL/migrations, EF Core mappings and runtime persistence remain unimplemented and assigned to Issue #9 and subsequent implementation work.

- **Issue #7 — Technical boundaries and component responsibilities:** consolidated all 22 approved decisions into Documentation/API_GUIDELINES/08-TECHNICAL-BOUNDARIES-AND-COMPONENT-RESPONSIBILITIES.md, including the dependency graph, layer responsibilities, transaction/concurrency, provider configuration, KUKULCAN component contracts, API boundaries/versioning, resilience, persistence, identity, audit, errors, i18n, lifecycle, idempotency, security, performance, deployment/migrations and quality.
- Added the Issue #7 acceptance-criteria matrix; AC2 is verified at the published dependency-boundary level (NuGet references and inspected package contracts), without claiming runtime API usage. Provider identifiers match the published enum and the unnecessary Application → SharedKernel reference was removed.
- Added the technical specification to the Documentation index and corrected the Architecture document's dependency direction and Issue #7 reference.
## Changed

- Updated the Functional Model to version 1.0.10 and aligned its ODT content with the Markdown source. Verified ODT package integrity, XML structure, revision metadata, new functional sections, page header and refreshed table of contents. Reviewed the complete 35-page PDF rendering visually using LibreOffice 26.8.3.1 from the Arch Linux package repositories; the cover, table of contents and all numbered content pages were checked. Temporary PDF and page images were removed after review. No production code, endpoints, authentication implementation or persistence changes were made.

### CHANGES — M02



- **Decision 7 — SaaS product-selector eligibility:** a Tenant is selectable only when its general lifecycle state is `Active` and it has an effective Tenant–Product contract for the requesting product. An applicable grace period counts as effective; `PendingActivation`, `Suspended` and `Archived` are excluded regardless of contract status. Added a standalone functional section and a list-selectable-Tenants use case with positive, negative and boundary outcomes.


- Added Documentation/API_GUIDELINES/02-TENANT-IDENTITY-LIFECYCLE.md as the consolidated functional specification for Issue #5.
- Added the matching extended ODT document with cover, revision history, unnumbered table of contents, document/version header and numbered content pages.
- Revised the Issue #5 specification to version 1.0.5: individually traceable minimum dossier requirements (TEN-DOS-041–050), natural-person proprietor requirements (TEN-DOS-051–060), and Decision 112 activation blockers/classification requirements (TEN-DOS-061–077), including data minimization. Added Decision 115 and 116 requirements TEN-DOS-079–099 for legal-capacity case handling and identity-data quality/coherence. Explicitly labelled Decision 117 access/confidentiality and Decision 118 retention/disposition sections, mapping them to TEN-DOS-036–040 and TEN-RET-001–040.
- Updated the ODT revision history and document-version text to 1.0.5; validated ZIP integrity and XML well-formedness. A rendering check was not available because LibreOffice is not installed on the current workstation.
- Updated the Documentation index and solution items to include the new Markdown/ODT pair.
- Preserved the pre-existing local Documentation/README.md correction that removes a link to the missing M01 changelog.
- Kept the Issue #4 Product–Deployment–Tenant and Tenant–Product contract specification separate in 03-FUNCTIONAL-MODEL.md.
- No production code, database schema, migrations, API endpoints or runtime behavior were implemented by this documentation change.

### CHANGES — M03

- Updated Documentation/ARCHITECTURE.md and its ODT companion to version 1.0.6, correcting the dependency direction and linking the Issue #7 technical specification.
- Synchronized the new technical specification Markdown/ODT pair at version 1.0.1, including cover metadata, revision history, unnumbered index, document/version header and page numbering. Validated both ODT packages and rendered PDFs.
- Verified the DatabaseProvider enum in the KUKULCAN.SharedKernel.Database main branch (SqlServer, PostgresSql, MySql); aligned the documented provider values with that published contract. Removed the unused direct KUKULCAN.SharedKernel package reference from Application, matching the approved dependency graph.
- No production code, tests, endpoints, authentication integrations, persistence, migrations or runtime behavior were changed.
---

# [1.0.0] - 2026-07-30

## Added

### Architecture

- Initial public architecture.
- Modular Shared Kernel design.
- Complete architectural audit.
- Frozen public API.
- Clean Architecture support.
- Domain-Driven Design building blocks.

### Results

- Functional Result pattern.
- Generic Result<T>.
- Rich Error model.
- CommonErrors.
- CommonErrorCodes.
- Error metadata support.
- Error composition helpers.

### Maybe

- Optional value representation.
- Null-free API.
- Functional optional pattern.

### Guards

- Argument validation helpers.
- Consistent guard clause API.

### Validation

- ValidationResult.
- ValidationFailure.
- ValidationExtensions.
- ValidationThrowExtensions.
- ValidationException.
- Integration with Result.

### Domain

- Entity.
- AggregateRoot.
- ValueObject.
- Enumeration.
- AuditableEntity.
- Domain model abstractions.

### Domain Events

- DomainEvent.
- IDomainEvent.
- Aggregate event collection.
- Event management infrastructure.

### Specifications

- Specification Pattern.
- Composite specifications.
- Expression-based specifications.

### Identifiers

- Strongly typed identifiers.
- EntityId<T> base implementation.

### Time

- IClock abstraction.
- SystemClock.
- FakeClock.
- Deterministic testing support.

### Globalization

- SupportedCulture.
- Culture parsing.
- Localization abstractions.
- Formatting abstractions.
- Localized models.

### Versioning

- SemanticVersion.
- Semantic Versioning 2.0 support.
- Parsing.
- Comparison.
- Validation.

### Internals

- StructuralComparer.
- DictionaryComparer.
- EnumerableComparer.
- ObjectFormatter.

### Documentation

- Complete XML documentation.
- GitHub README.
- Architecture documentation.
- Usage examples.
- Mermaid diagrams.
- Public API documentation.

---

## Changed

### General

- Entire framework reviewed module by module.
- Consistent naming across all modules.
- Public API simplified.
- Internal implementation reorganized.
- Architectural responsibilities clarified.

### Results

- Final Error model.
- Final Result API.
- Improved error consistency.

### Validation

- Final ValidationResult implementation.
- Improved Result integration.
- Validation pipeline simplified.

### Domain

- AggregateRoot event management refined.
- Enumeration finalized.
- Entity model stabilized.

### Globalization

- Unified culture abstractions.
- Formatting interfaces aligned.

### Versioning

- SemanticVersion redesigned as immutable Value Object.

---

## Removed

### Architecture

- Architectural inconsistencies discovered during the audit.
- Duplicate responsibilities.
- Experimental APIs not aligned with the final architecture.

### Validation

- Obsolete validation concepts.
- Redundant validation helpers.

### Results

- Legacy error patterns.
- Inconsistent helper methods.

---

## Fixed

### General

- XML documentation inconsistencies.
- Nullable reference warnings.
- Internal equality behavior.
- Structural comparison issues.

### Results

- Error propagation.
- Result consistency.
- Generic Result behavior.

### Validation

- Conversion between ValidationResult and Result.
- Validation extension behavior.

### Internals

- StructuralComparer implementation.
- DictionaryComparer implementation.
- EnumerableComparer implementation.

### Time

- FakeClock behaviour.
- Time manipulation methods.

---

## Security

No known security vulnerabilities at the time of this release.

---

# Upgrade Notes

This is the first public beta release.

No migration steps are required.

---

# Compatibility

| Component                | Status    |
|--------------------------|-----------|
| .NET 10                  | Supported |
| Nullable Reference Types | Enabled   |
| File Scoped Namespaces   | Enabled   |
| Clean Architecture       | Supported |
| Domain-Driven Design     | Supported |
| Semantic Versioning 2.0  | Supported |

---

# Frozen Modules

The following modules are considered architecturally frozen for **v1.0.0**.

- Abstractions
- Attributes
- Collections
- Domain
- DomainEvents
- Exceptions
- Globalization
- Guards
- Identifiers
- Internals
- Maybe
- Results
- Specifications
- Time
- Validation
- Versioning

Future changes to these modules will prioritize backward compatibility.

---

# Release Summary

**KUKULCAN.SharedKernel v1.0.0** represents the first public beta of the framework.

This release provides a stable architectural foundation for building enterprise applications following Domain-Driven Design and Clean Architecture.

The public API has been reviewed, audited and frozen to provide a predictable and maintainable development experience.

Future releases will focus on:

- Bug fixes.
- Performance improvements.
- Documentation.
- Additional unit tests.
- New features without breaking the public API.

