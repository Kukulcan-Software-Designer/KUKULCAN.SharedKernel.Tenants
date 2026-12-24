# Functional Model and Lifecycle

**Document version:** 1.0.24
**Status:** Issue #4 functional decisions approved; Issue #6 decisions 1–7 approved; Issue #8 Product/Deployment persistence, Tenant identity/profile, TenantLegalIdentity, TenantLocation and SaaS suspension-record creation and reactivation request/evidence/review/authorization/execution Domain/Application/persistence increments implemented; direct reactivation entry points remain internal to the trusted Application assembly; Auth permission, evidence-verification and live eligibility adapters default fail-closed, while trusted HTTP endpoints and the broader suspension request/approval workflow remain pending; initial activation, ordinary/critical suspension orchestration and archival workflows remain pending; TenantLegalIdentity maintenance and TenantLocation repository/use cases/endpoints remain pending; complete TerritorialCalendar, territorial resolution, calendar-version adoption and grace-calculation rules approved, while runtime implementation and provider migrations remain open
**Last updated:** 2026-12-24

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-21 | Initial functional-model document. |
| 1.0.1 | 2026-12-21 | Added approved Product–Deployment–Tenant relationships and SaaS/On-Premises deployment rules. |
| 1.0.2 | 2026-12-21 | Added Tenant–Product contract lifecycle and natural expiry/grace rules. |
| 1.0.3 | 2026-12-21 | Added cancellation, future-period and territorial-calendar clarifications. |
| 1.0.4 | 2026-12-21 | Corrected cancellation and future-annulment rules; clarified administrative visibility, concurrent cancellation handling and explicitly authorized territorial grace recalculation. |
| 1.0.5 | 2026-12-22 | Added approved Issue #6 SaaS self-registration and assisted-registration decisions 1–6, including responsibility, documentary evidence, incomplete dossiers, shared completion and continuous company consultation. |
| 1.0.6 | 2026-12-22 | Added the independent SaaS product-selector eligibility section for Issue #6 Decision 7, including the effective-contract/grace rule, lifecycle exclusions, evaluation outcomes and use-case boundaries. |
| 1.0.7 | 2026-12-22 | Added SaaS Tenant administration use cases, local On-Premises installation and administration procedures, and functional validation, conflict and missing-resource scenarios; aligned the common use-case structure. |
| 1.0.8 | 2026-12-22 | Added separate SaaS administrative catalogue search by legal name and legal identifiers, and individual Tenant consultation by immutable TenantId, with actors, preconditions, outcomes and failure cases. |
| 1.0.9 | 2026-12-22 | Defined partial matching for legal names and exact matching after normalization for legal identifiers in the SaaS administrative catalogue search. |
| 1.0.10 | 2026-12-22 | Defined AND as the default combination for multiple search criteria; OR is used only when explicitly requested. |
| 1.0.11 | 2026-12-23 | Aligned conceptual entity design status with the approved Issue #8 provider-neutral relational model and linked its authoritative specification. |
| 1.0.12 | 2026-12-23 | Clarified that Issue #8 owns the approved provider-neutral logical identifiers and constraints while Issue #9 owns provider-specific physical mapping and migrations. |
| 1.0.13 | 2026-12-23 | Added the approved initial-registration evidence-storage lifecycle: RegistrationReference ownership before Tenant creation and audited transactional Tenant assignment. |
| 1.0.14 | 2026-12-23 | Added the explicit Product and Deployment preparation/publication lifecycle, immutable post-publication codes, and operational restrictions for Draft catalogue records. |
| 1.0.15 | 2026-12-23 | Documented the eight implemented Product/Deployment Application commands, transactional orchestration, audit drafts, expected-version checks and active-Deployment guard for Product deactivation; clarified that Infrastructure persistence remains pending. |
| 1.0.16 | 2026-12-23 | Records the initial Product/Deployment Infrastructure persistence, durable audit and transactional concurrency implementation, API composition-root registration and cross-provider verification; distinguishes remaining model and endpoint work. |
| 1.0.17 | 2026-12-23 | Clarifies authoritative territorial resolution, exact jurisdiction/scope/territory matching, fail-closed behavior and immutable calendar-version snapshots for current and historical location records. |
| 1.0.18 | 2026-12-23 | Aligns grace calculations with the versioned configurable working week and effective holiday set; defines full hierarchy resolution, explicit adoption of current calendar versions, immutable historical references and the no-calendar failure rule. |
| 1.0.19 | 2026-12-24 | Reconciles functional implementation status with the code: TenantLocation Domain/initial persistence exists, while location maintenance use cases and all TerritorialCalendar/resolver/grace runtime behavior remain pending. |
| 1.0.20 | 2026-12-24 | Corrects the implementation matrix: Product/Deployment persistence and Tenant profile/SaaS lifecycle are implemented; TenantLegalIdentity has an Application repository port/adapter, while its maintenance use cases/endpoints and TenantLocation repository/use cases/endpoints remain pending. |
| 1.0.21 | 2026-12-24 | Distinguishes the implemented low-level SaaS lifecycle state transitions from the still-pending authorized activation, suspension, reactivation and archival workflows; records the direct Suspended-to-Active transition guard gap. |
| 1.0.22 | 2026-12-24 | Closes the direct Suspended-to-Active bypass by restricting the low-level Activate method to PendingActivation; the authorized reactivation request/review/authorization/execution use cases remain pending. |
| 1.0.23 | 2026-12-24 | Reconciles implementation status with the reactivation Domain/Application/persistence workflow and its fail-closed external authorization/eligibility and pending HTTP/suspension-creation boundaries. |
| 1.0.24 | 2026-12-24 | Records transactional suspension creation, evidence verification at review and execution, fresh blocker revalidation and atomic lifecycle/request audit; external adapters and trusted HTTP endpoints remain pending. |

## Functional responsibility

The service owns the central SaaS company catalogue and the Tenant–Product contract relationship. It exposes controlled operations for tenant discovery, subscription availability, location administration and contractual lifecycle administration. Tenants does not manage end-user accounts, credentials, memberships, roles, permissions, sessions or product business data.

## Approved deployment principles

- Deployment mode is explicit per installation: SaaS or On-Premises. It is never inferred or switched automatically.
- SaaS has one central authoritative company catalogue. Product-local shadow catalogues and substitute tenant identities are prohibited.
- On-Premises has exactly one locally configured Tenant per installation. That Tenant identity is independent from any SaaS Tenant belonging to the same real-world company and from Tenant identities in other On-Premises installations.
- A SaaS host must verify central Tenants availability before completing startup. If unavailable, it must not enable the application and must display a Tenants-unavailable error screen.
- A Tenants outage after successful startup follows the approved runtime fail-safe policy. Detailed operation rules are defined in ARCHITECTURE.md and the relevant contracts.
- SaaS login presents username, password and a tenant selector. On-Premises login presents username and password only; tenant context comes from protected local installation configuration.
- Product, Deployment and Tenant are distinct identity dimensions. Their approved relationships and cardinalities are defined below; provider-neutral identifiers and relational constraints are approved in Issue #8, provider-specific mapping belongs to Issue #9, and runtime isolation enforcement remains with its owning technical/security issues.

## Approved Product, Deployment and Tenant model — Issue #4

### Product and Deployment preparation/publication lifecycle

The Domain and Application layers now implement the first Product/Deployment lifecycle increment. Application exposes eight MediatR commands: create, publish, deactivate and reactivate for both Product and Deployment. The handlers validate existence, lifecycle state, canonical-code uniqueness and approved cross-aggregate conditions; commands that mutate existing aggregates also validate the expected aggregate version. A Product cannot be deactivated while it has an Active Deployment; no cascade is performed. Deployment creation/publication/reactivation requires an Active owning Product where specified by the lifecycle rules, and SaaS Deployment uniqueness is checked across all states.

Each command captures an immutable actor snapshot and reason, creates an audit-event draft with before/after snapshots, and executes through the Application transaction boundary. Failed results roll back; optimistic-concurrency exceptions are translated to failed Results. The initial Infrastructure increment now supplies concrete Product/Deployment repositories, a serializable EF Core unit of work, durable audit-event and aggregate-sequence persistence, provider-specific uniqueness and optimistic concurrency. These adapters are registered by the API composition root and are covered by Infrastructure and API integration tests. This implementation is limited to Product/Deployment; it does not imply persistence for the remaining catalogue/evidence model, provider migrations, or business HTTP endpoints.

- Product and Deployment records are created in `Draft`; creation does not make them operational or selectable.
- Publishing is an explicit, audited `Draft` → `Active` transition. A published record cannot return to `Draft`.
- ProductCode and DeploymentCode may be changed only while their records are Draft; publication makes each code immutable. Product Name and Description remain editable after publication.
- ProductId and DeploymentType are immutable from Deployment creation. A Deployment may be published only while its owning Product is Active.
- Draft Products cannot receive contracts, Deployments, associations or activations. Draft Deployments cannot receive Tenant associations or activations.
- Published records may be explicitly deactivated and reactivated. Reactivation of a Deployment requires its Product to be Active. Publication, deactivation and reactivation are audited and versioned.
- On-Premises installation publishes its Deployment in the same local transaction that creates the protected Tenant and exclusive association.

### SaaS tenant catalogue and product subscriptions

- KUKULCAN operates one central Tenants service and one authoritative SaaS catalogue of companies. A Tenant represents a company, not a product-specific copy.
- A company may contract one or several KUKULCAN applications.
- An explicit Tenant–Product subscription/contract determines whether the company is commercially eligible for that product. Each product's tenant selector shows only companies that have contracted that product and whose general Tenant lifecycle state also permits selection.
- **Issue #6, Decision 7 — selector eligibility:** a Tenant is selectable for a product only when its general lifecycle state is `Active` AND it has an effective Tenant–Product contract for that product. An applicable contract grace period counts as effective for selector visibility. `PendingActivation`, `Suspended` and `Archived` Tenants are excluded even if a current contract or grace period exists. Both conditions are mandatory; neither substitutes for the other.
- A company contracting multiple products appears in each corresponding product selector. Product-specific catalogues are prohibited.
- Product consumers must be identified through trusted service-to-service authentication; a product name or identifier supplied by an untrusted client is insufficient. Detailed security and HTTP behavior remains assigned to Issues #10 and #11.
- A future scheduled subscription does not make the Tenant visible in the product selector before its effective start date. During an applicable grace period the Tenant remains visible; after grace expires and access is blocked, it is removed from the selector.

### SaaS deployment and versioning

- Each SaaS application has one shared deployment serving all tenants that have contracted it. Customers of the same product use the same deployed application version.
- KUKULCAN maintains each SaaS deployment on the latest published application and compatible SharedKernel library versions. Updates are included in the SaaS service.
- Different products have distinct deployments and may follow independent release schedules.
- Tenant data remains logically isolated inside the shared deployment; shared infrastructure does not grant cross-tenant access.

### On-Premises deployment, identity and version entitlement

- Each On-Premises customer installation is an independent deployment and has exactly one locally configured Tenant.
- The On-Premises Tenant identity is unique to that installation. It is not shared with a central SaaS Tenant for the same company or with another On-Premises installation of that company.
- Tenant resolution and administration are local and do not require Internet access or the central Tenants service.
- The application version format is `xx.yy.zzz`: `xx` represents paid major-version updates; `yy` represents paid feature updates; `zzz` represents free security updates. Only increments to `zzz` are free. For example, from `1.0.000`, `1.0.001` is a free security update, while `1.1.000` and `2.0.000` are paid updates.
- `KUKULCAN.UPGRADES` is installed with the application, checks KUKULCAN repositories daily and is configurable through JSON.
- UPGRADES automatically downloads eligible free `zzz` security updates. It does not automatically download paid `xx` or `yy` updates without the corresponding commercial entitlement.
- Automatic installation, restart, rollback, package-signature/integrity verification, repository authentication and entitlement-validation mechanics remain technical/operational contracts. Approval of automatic download does not approve unattended installation.

### Approved logical cardinalities

| Relationship | SaaS | On-Premises |
|---|---|---|
| Product → Deployment | Exactly one shared deployment per SaaS product in this model | One product may have multiple independent deployments, one per customer installation |
| Deployment → Tenant | One shared product deployment serves multiple subscribed tenants | Exactly one locally configured tenant per installation |
| Product ↔ Tenant | Many-to-many through the explicit Tenant–Product subscription | Local tenant context is installation-bound; central SaaS subscriptions do not govern local resolution |

The reverse cardinality from an On-Premises Tenant to its installations is not constrained by this decision. These are logical architecture cardinalities. Issue #8 has approved provider-neutral keys, foreign keys and uniqueness constraints in the relational model; provider-specific representation and migrations remain assigned to Issue #9.

## Tenant–Product contract lifecycle

### Identity, periods and non-overlap

- Tenant and Product identities remain stable across renewals, cancellations and re-contracting.
- Each Tenant–Product contract period is an independent historical period. Re-contracting never overwrites or reuses a previous period.
- A Tenant may contract a product for exactly one of four durations: 6 months, 1 year, 2 years or 5 years. These options apply to initial contracts, renewals and new contracts.
- Contract start and end are natural dates, without a time component. All date interpretation uses the local calendar/time-zone context of the Tenant's registered country.
- A contract becomes effective at the beginning of its start date (00:00 in the Tenant's local date context). It remains valid through the whole end date, inclusive, and ceases to be valid at the beginning of the following date.
- Duration calculation preserves the last calendar day of the month. If the equivalent day does not exist in the ending month, the ending date is the last day of that month (for example, August 31 plus six months ends on the last day of February).
- For a given Tenant–Product pair, no two contract periods may overlap, whether current or future. A duration modification that would create an overlap must be rejected without changing the original duration or dates.
- A future period is not visible in the product selector before its start date. It becomes effective at the beginning of its start date if all other availability conditions are satisfied.
- Only one current contract can be effective for a Tenant–Product pair at a time. Re-contracting may be formalized in advance; a renewal of a current period starts on the day after the previous period's final validity date.

### Natural expiry and grace

- The contract end date is the last valid day. Natural expiry takes effect on the following natural date; the stored time component, if any, is ignored.
- The grace period begins on that following date if it is a working day; otherwise it begins on the next working day.
- Grace lasts five working days. Working days are determined exclusively by the `WorkingWeekMask` of the exact `TerritorialCalendarVersion` assigned to the applicable `TenantLocationVersion`, together with that version's date overrides. No weekday, including Saturday or Sunday, is globally presumed to be non-working.
- Every grace calculation requires an assigned territorial calendar version. If the applicable location version has no calendar, the calculation is rejected; no implicit/default calendar or inferred working week is permitted.
- The calendar is determined by the Tenant's registered location. Each specific territorial calendar version contains the complete effective holiday set for its territory, including applicable national and territorial holidays (for example, Spain national and autonomous-community holidays, Mexico national and state holidays, or United States federal and state holidays). These sets are maintained directly in each calendar version and are not composed through runtime inheritance or combination.
- During grace, normal access continues. A WARNING is displayed at authentication and throughout all application screens.
- At grace expiry, access is blocked immediately, including for already authenticated sessions, and the Tenant is removed from the product selector.
- Renewal during natural-expiry grace starts the new period on the day after the previous period's last valid date. The warning is removed immediately and normal access is restored without a second grace period.
- After natural grace has expired, a new contract may be formalized. Access returns when the new period becomes effective; no KUKULCAN administrative intervention is required. The new start date is the date agreed in the new contract and does not alter the previous period.

### Voluntary cancellation by the Tenant

- The Tenant may request cancellation of its Tenant–Product contract. The request date is a natural date in the Tenant's local date context; cancellation becomes effective on the following natural date.
- The Tenant must provide a mandatory free-text reason. There is no predefined reason catalogue. The reason is retained only in KUKULCAN's internal history and is not shown on the authentication screen or to other Tenant users.
- The five-working-day grace begins on the effective cancellation date if it is a working day, or on the next working day otherwise. Normal access continues during grace.
- The warning identifies voluntary cancellation, distinguishing it from natural expiry. At grace expiry, existing sessions are blocked and the Tenant is removed from the product selector.
- The Tenant may revoke its voluntary cancellation only during grace. Revocation restores the original current contract and every future period cancelled by that same request, preserving all original dates; it creates no new period and removes the warning immediately.
- After voluntary grace expires, the cancellation and the future periods cancelled by it are irreversible. Restoring access requires a new contract and a new period.
- The Tenant may not formalize a new contract for the same product until the voluntary-cancellation grace period has ended. This restriction applies throughout the full five-working-day grace period.

### Administrative cancellation by KUKULCAN

- KUKULCAN may administratively cancel only a currently effective Tenant–Product contract; it cannot administratively cancel an isolated future period.
- Every administrative cancellation requires exactly one principal cause from this extensible catalogue: `CONTRACT_BREACH`, `NON_PAYMENT`, `FRAUD`, `COMMERCIAL_DECISION` or `OTHER`.
- An internal explanatory description is mandatory for every administrative cancellation, including the four standard causes. For `OTHER`, the description is also required. The cause and description are internal information visible only to KUKULCAN and expressly authorized internal users. They are never exposed to the Tenant or its users, in the application or on the authentication screen.
- The cancellation becomes effective on the natural date of KUKULCAN's authorization, interpreted in the Tenant's local date context. Grace begins on that date if it is a working day, or on the next working day otherwise.
- The same five-working-day grace applies. Normal access continues during grace. The warning identifies the contract as CANCELLED. At grace expiry, existing sessions are blocked and the Tenant is removed from the selector.
- If future periods are already scheduled, the administrative cancellation also cancels all those periods. This is one administrative operation and creates only one grace period from the current contract. The same principal cause and internal description are associated with every affected future period.
- If KUKULCAN initiates an administrative cancellation while a voluntary-cancellation request is pending and has not yet become effective, the administrative cancellation is permitted. Both operations remain independent records in the history. KUKULCAN must expressly resolve the effects of both operations to prevent duplicate cancellations or incompatible grace periods.
- If a voluntary-cancellation request is submitted while an administrative cancellation is pending, the Tenant may submit it. The two operations remain independent records in the history, and KUKULCAN must expressly resolve their effects under the same rules, preventing duplicate cancellations or incompatible grace periods.
- KUKULCAN may revoke an administrative cancellation during grace. Revocation restores the original current period and all future periods cancelled by the operation, preserving their original dates; it restores access immediately, removes the warning and creates no new periods. The revocation is separately audited.
- After the administrative-cancellation grace period has ended, revocation is exceptional and requires a new express authorization from KUKULCAN. The exceptional revocation and its authorization must be separately recorded in the audit history.

### Future contract annulment and duration changes

- The Tenant may request the independent annulment of a future scheduled contract without cancelling the currently effective contract. The annulment may be executed only after express authorization by KUKULCAN.
- The annulment request must include a mandatory reason. The request, KUKULCAN's authorization or rejection, and the resulting annulment must be recorded in the audit history. The reason format, effective timing and any grace-period effects are not defined by this decision and must not be inferred.
- The Tenant may modify only the duration of a future contract, and only until the day before its start date. The start date and all other agreed conditions remain unchanged.
- The Tenant may modify the duration repeatedly before the start date, selecting only 6 months, 1 year, 2 years or 5 years. Every modification is recorded in history.
- If a modification would overlap another period for the same Tenant–Product pair, it is rejected and the original duration and dates remain intact. A contract cannot be modified once it becomes effective.

### Re-contracting and renewal

- If a company contracts the same product again after a previous period, this is re-contracting. The Tenant and Product identities remain the same, but the new validity period is a new independent record.
- A future renewal may be formalized before the current contract expires and may be scheduled to start the day after the previous period's final validity date. Periods may touch but must never overlap.
- If a new contract is formalized after grace has ended, its agreed start date is retained even if there is a gap after the previous period. No previous contract is retroactively changed.
- If no current contract and no active grace period exist, the Tenant–Product relationship has no active subscription and the Tenant is absent from that product's selector.

## Tenant location and territorial calendars

### Location change request lifecycle

- The Tenant may request a location change. The requested country and territory must be verifiable in the supported territorial catalogues before submission.
- Only one location-change request may be pending for a Tenant at a time, regardless of the requested country or territory.
- While a request is pending, the previous registered location remains effective. The territorial calendar does not change and no grace period is recalculated.
- KUKULCAN must either authorize or reject the exact location requested. It cannot edit the requested country or territory. If the data is incorrect, KUKULCAN rejects the request and the Tenant may submit a corrected request.
- KUKULCAN must provide a mandatory reason when rejecting a request. The rejection and reason are retained in the audit history.
- The Tenant may withdraw its request while it is pending. Withdrawal is recorded and does not change the registered location or trigger recalculation.
- After rejection or withdrawal, the Tenant may submit another request without a waiting period or attempt limit.
- Authorization makes the requested location effective on the natural authorization date, interpreted using the Tenant's local date context. The new territorial calendar applies from that effective date.
- A location change applies to all products of the Tenant, not just one Tenant–Product contract.

### Territorial catalogues and historical identity

- Supported country and territory codes and their parent-child relationship must be verifiable before a location request can be submitted.
- Territorial verification uses the Application-owned `ITerritoryResolver` contract backed by an authoritative reference catalogue and canonical codes, not fuzzy display-name matching, postal-code inference or database collation. For a structured address, the resolver returns the complete canonical hierarchy: country, jurisdiction, every available Region, Province and Municipality node, exact parent-child relationships, and the authoritative source and dataset version. Resolution is independent of any requested calendar; the calendar compatibility policy selects the node matching its `TerritorialScope` and compares `JurisdictionCode` and `TerritoryCode` exactly. The complete result and provenance are retained in audit.
- If the address is incomplete, the territory is ambiguous, or the authoritative catalogue cannot establish the exact relationship, the request is rejected; the system must not guess or silently fall back to a broader territorial level.
- A country or territory marked inactive, retired or removed from the current catalogue remains selectable in a new request only if its canonical code and territorial relationship can still be verified in the historical reference catalogue.
- Catalogue deactivation does not change an existing Tenant location, invalidate historical records or trigger a grace recalculation. A location's exact assigned calendar-version snapshot is retained even if that version is later superseded or its calendar becomes inactive.
- Each location-change history record preserves the previous and new country and territory names and canonical codes as they existed at the time of the change, even if the current catalogue later changes those names or codes. The audit record also preserves the authoritative reference source and dataset version used to validate the requested territory.
- Each change records the date and time, requester, authorizer, decision and applicable reason. A pending, rejected or withdrawn request must not be confused with an authorized effective location change.

### Grace recalculation after an authorized location change

- KUKULCAN's authorization of a location change expressly includes authorization to recalculate every grace period that is still active across all products. The location-change authorization and the recalculation authorization are distinct decisions and must be identified separately in the audit history, even though they are granted together in the same resolution.
- Every affected active grace period is recalculated from its first day using exclusively the newly authorized location's territorial calendar, including days before the location change's effective date. Both the recalculated start date and end date must be determined using that calendar.
- The recalculated end/block date may advance or be delayed. The previous location and calendar remain part of the audit evidence.
- A location change does not restore access or alter contract states for a Tenant that already lost access before the location change. Only grace periods still active at the effective date are recalculated.
- Each recalculation history entry preserves: previous grace start and end dates; newly calculated start and end dates; country and territory used for each calculation; recalculation date; affected Tenant–Product contract period; reason; and reference to the authorized location change.
- An official calendar update affects calculations only after its new Published version has been expressly adopted by creating a new `TenantLocationVersion`. New calculations use the exact calendar version assigned to the applicable location version; publication alone does not change the current assignment.
- Adoption does not automatically alter or recalculate an in-progress grace period. Such a recalculation requires its own explicit authorization. The existing location-change workflow continues to authorize recalculation of active grace periods as a distinct, separately audited decision, using the exact calendar version adopted by the newly authorized location version.

## Dates, calendars and audit semantics

- Functional contract, cancellation, location-effective and grace-boundary dates are natural dates without a time component. They are interpreted using the local date context of the Tenant's registered country/location to account for differences between countries.
- Audit events that explicitly require date and time (for example, who requested, authorized, rejected or withdrew a location change) retain their event timestamp as audit metadata. This does not turn contractual effective dates or grace calculations into time-of-day calculations.
- Working days are defined by the exact assigned calendar version's non-empty `WorkingWeekMask` (one to seven weekdays) and its date-specific overrides. A `WorkingDay` override makes the date working; `Weekend`, `PublicHoliday`, `RegionalHoliday`, `LocalHoliday` and `ExceptionalNonWorkingDay` make it non-working. There is no global Saturday/Sunday rule.
- Publishing a new calendar version does not change any Tenant's assigned calendar. Adoption requires a new `TenantLocationVersion`, which must reference the latest Published version of an Active, territorially compatible calendar. A new location version created for an address, time-zone, Main-designation or purpose change is also a new assignment: it must adopt the latest eligible version rather than copy a Superseded or inactive reference. Existing location versions retain their exact historical references.
- Calendar updates do not retroactively alter ongoing grace calculations. An explicit calendar-version adoption affects new calculations from the new location version's effective date; an in-progress grace period is not recalculated unless a separate recalculation is expressly authorized. An authorized location change expressly includes recalculation authorization for all grace periods still active at the effective date; both authorizations remain separately identifiable in the audit history.

## Historical traceability and audit

- Every transition of a contract or contract period creates an independent historical record containing the previous state, new state, natural change date, actor and reason when applicable. Later transitions never overwrite earlier records.
- Relevant operations include contract creation/re-contracting, scheduled-period modification, future-period annulment, natural expiry, voluntary cancellation and revocation, administrative cancellation and revocation, and location-change request/authorization/rejection/withdrawal.
- A location change also preserves the previous and new country/territory names and codes, requester, authorizer and event date/time.
- A grace recalculation preserves the before/after dates, calendars, affected period, reason and authorized location-change reference.
- An administrative cancellation affecting future periods is one operation and one grace period, but its cause and description are associated with every affected period.
- Historical records must remain understandable even if current catalogue names, codes or statuses later change.

## Conceptual entities

| Concept | Meaning | Design status |
|---|---|---|
| Product | A KUKULCAN application that a company may contract | Draft/Active/Inactive lifecycle, explicit publication and post-publication ProductCode immutability; Application lifecycle commands; EF Core persistence/repository, durable audit and transactional concurrency implemented; business HTTP endpoints and migrations pending |
| Deployment | One shared deployment per SaaS product, or an independent On-Premises installation | Draft/Active/Inactive lifecycle, explicit publication, immutable post-publication DeploymentCode and immutable ProductId/DeploymentType; Application lifecycle commands; EF Core persistence/repository, SaaS Deployment reservation, durable audit and transactional concurrency implemented; business HTTP endpoints and migrations pending |
| Tenant | A company with one global identity in the central SaaS catalogue; one installation-specific identity On-Premises | Immutable Tenant profile and separate SaaS-only lifecycle Domain/EF persistence implemented. Application implements transactional suspension-record creation, reactivation request/evidence, KUKULCAN review, independent authorization/rejection and execution with cause/evidence verification, fresh blocker checks and audit. Auth, evidence-verification and eligibility adapters remain fail-closed; trusted HTTP endpoints and the broader suspension request/approval workflow remain pending. Initial activation, archival and On-Premises exactly-one-Tenant enforcement remain pending |
| Tenant–Product contract | Explicit relationship and independent validity periods indicating which products a company has contracted | Functional lifecycle and provider-neutral contract/period model approved in Issues #4 and #8 |
| Location-change request | Tenant request requiring KUKULCAN authorization | Functional lifecycle approved; request/target persistence model approved in Issue #8 |
| Contract transition/audit record | Immutable evidence of a state transition or lifecycle operation | AuditEvent structure and append-only persistence model approved in Issue #8 |
| Territorial calendar | Official working-day calendar determined by Tenant location | Functional rules and versioned calendar persistence model approved in Issue #8 |

The provider-neutral entity, key, relationship, temporal, integrity and index design is consolidated in [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). Provider-specific DDL and migrations remain assigned to Issue #9.

## SaaS tenant registration and assisted registration — Issue #6

This section records the approved Issue #6 decisions for initiating and completing a SaaS Tenant registration dossier. It does not replace the identity, evidence, verification or activation requirements in the companion Tenant Identity, Lifecycle and Retention specification.

### Registration channels

- A company may initiate its own registration (self-registration).
- An authorized KUKULCAN administrator or agent may initiate registration on behalf of the company (assisted registration).
- These channels determine who may initiate the dossier only. Initiation does not activate the Tenant, authorize product operation or create a Tenant–Product contract.
- Both channels remain subject to the same legal-identity, documentary-evidence, verification and activation requirements approved in Issue #5.
- This registration model applies to the central SaaS catalogue. On-Premises continues to use its separately approved single-Tenant installation procedure.

### Use case: initiate company self-registration

**Actor**
- The company initiating its own registration.

**Preconditions**
- The operation concerns the central SaaS catalogue.
- The company is initiating its own registration rather than acting through a KUKULCAN-assisted registration.

**Main flow**
1. The company initiates its registration in the central SaaS catalogue.
2. The registration proceeds under the same legal-identity, documentary-evidence, verification and activation requirements approved in Issue #5.
3. Any activation request, review and decision follows the Issue #5 procedure; initiation itself does not activate the Tenant.

**Result and invariant**
- A company can initiate its own SaaS registration. The initiation channel does not relax identity, evidence or activation requirements and does not create a product contract.

**Failure and pending outcome**
- Missing mandatory identity information or evidence is handled under the pending-information and activation-blocker rules in Issue #5. This Issue #6 decision does not define additional self-registration error or recovery semantics.

### Assisted registration: responsibility and evidence

- The contracting company is responsible for providing the legal-identity data and for the truthfulness and accuracy of the information it supplies.
- KUKULCAN's authorized administrator or agent enters the information into the registration dossier on the company's behalf. Data entry by KUKULCAN does not transfer responsibility for the content.
- Documentary evidence supplied by the company is the basis for supporting the declared legal-identity information and its veracity.
- A separate express confirmation or declaration by the representative is not an additional requirement under this decision. This does not waive the documentary evidence or legal-representation evidence required by Issue #5.
- KUKULCAN may initiate the dossier before all required information and documents are available. The dossier remains pending completion/information while required items are missing.
- Initiating an incomplete dossier does not activate the Tenant or authorize it to operate. The activation procedure and its blockers remain governed by Issue #5.

### Evidence storage before Tenant creation

A company may submit documentary evidence during its initial SaaS registration before a TenantId exists. The system must accept and track the evidence and its external-storage operations without inventing a provisional Tenant identity.

- The initial TenantRequest and its immutable RegistrationReference establish ownership until the Tenant is created.
- Each evidence storage operation is durably recorded against the exact TenantEvidenceVersion. While the request has no TenantId, the operation has no TenantId and is correlated by the RegistrationReference.
- Storage access and isolation during this phase are enforced against the registration/request/evidence chain, including when physical storage locations are shared.
- When the initial request is approved, Tenant creation, request linkage and assignment of the resulting TenantId to its related evidence storage operations occur atomically and are audited. RegistrationReference remains unchanged as provenance; an assigned TenantId cannot later be cleared, changed or transferred.
- The storage operation record is separate from execution of the external storage action. Pending, running or failed external work remains durable and recoverable across approval; the worker must resolve the current ownership context before continuing.
- Rejected or cancelled requests retain their evidence and operation history under the applicable retention, Legal Hold and disposition rules.

The relational attributes, referential integrity, concurrency and provider-neutral transaction requirements are defined in [09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md](09-PROVIDER-NEUTRAL-TENANT-RELATIONAL-MODEL.md). This functional rule does not prescribe a storage vendor, physical path, bucket layout or provider-specific DDL.

### Completing and consulting an assisted dossier

- An assisted dossier may be completed by either an authorized KUKULCAN administrator or agent, acting within their assigned responsibilities, or the contracting company, through a secure mechanism that grants access to its dossier.
- The company supplies the information and documentary evidence for which it is responsible. KUKULCAN personnel enter or update information within their authorized responsibilities and perform the applicable review.
- The company may consult the dossier's status and observations throughout the process, including while KUKULCAN is reviewing the dossier. Consultation is not conditional on a request for further information.
- Company access is read-only for status and observations: it does not grant authority to alter review observations, review outcomes or activation decisions.
- The secure access mechanism, identity proofing, authorization scopes, communication channels and technical access controls remain implementation/security contracts for the relevant downstream issues. This functional decision does not prescribe a particular technology.

### Use case: initiate and complete assisted SaaS registration

**Actors**
- Primary initiator: an authorized KUKULCAN administrator or agent.
- Information and evidence provider: the contracting company.
- Additional participant: an authorized KUKULCAN administrator or agent who completes or reviews the dossier.
- The contracting company also acts as a read-only dossier consulter through the secure access mechanism.

**Preconditions**
- The operation concerns the central SaaS catalogue.
- The KUKULCAN initiator is an authorized administrator or agent.
- The company to which the dossier relates can be identified sufficiently to start the registration process; detailed identity and duplicate validation follow Issue #5.
- A secure company access mechanism is available before the company is granted access to the dossier. Its technical design is not specified here.

**Main flow**
1. An authorized KUKULCAN administrator or agent initiates a registration dossier on behalf of the company.
2. KUKULCAN enters the company information available at initiation.
3. The dossier records which required information or documentary evidence remains outstanding; the dossier stays pending completion/information while required items are missing.
4. The company accesses the dossier securely, consults its status and observations, and supplies the information and documentary evidence for which it is responsible.
5. An authorized KUKULCAN administrator or agent may also complete or update the dossier within their responsibilities.
6. The company can continue consulting the status and observations while KUKULCAN reviews the dossier.
7. Once the dossier is complete, the applicable identity review and activation procedure proceeds under Issue #5. Completion alone does not activate the Tenant.

**Results and invariants**
- The dossier preserves the distinction between the company's responsibility for the truthfulness of its supplied data and KUKULCAN's responsibility for entering information it receives.
- Documentary evidence supports the declared legal identity; no separate express confirmation is added by this decision.
- Both parties can contribute within their respective responsibilities, while company consultation remains available throughout the process.
- The Tenant lifecycle and activation outcome are not changed merely by dossier initiation, completion or consultation.

**Incomplete and exceptional outcomes**
- If required data or evidence is missing, the dossier remains pending completion/information and cannot be treated as an activation-ready dossier.
- If the company cannot access the dossier securely, company access and submission cannot proceed through that mechanism; the technical recovery and support behavior remain to be specified.
- If identity, evidence, representation, duplicate or other activation requirements are not satisfied, the applicable Issue #5 review and activation blockers govern the outcome.
- Detailed duplicate-resolution, rejection, withdrawal, notification, concurrency, retry and error semantics are not newly defined by these Issue #6 decisions and must not be inferred.

### Decision boundary

The seven approved Issue #6 decisions documented in this section and the independent selector-eligibility section define the registration channels, responsibility for assisted data entry, documentary basis, permission to begin with an incomplete dossier, shared completion responsibilities and continuous company consultation and product-selector eligibility. They do not define endpoint contracts, credential issuance, authentication protocols, role/permission names, evidence file formats, retention periods, review SLAs or implementation status.

## SaaS product-selector eligibility — Issue #6, Decision 7

This rule governs whether a company/Tenant is discoverable and selectable in the tenant selector of a SaaS product. It is independent of the Tenant lifecycle and Tenant–Product contract lifecycles: neither lifecycle changes the other, and selector eligibility is derived from both.

### Mandatory eligibility conditions

A Tenant is selectable for a given SaaS product if and only if both conditions are true at the time the selector is evaluated:

1. The Tenant's general lifecycle state is `Active`.
2. The Tenant has an effective Tenant–Product contract for the product requesting the selector.

An applicable contract grace period counts as effective for selector visibility. A future contract that has not reached its effective start date does not qualify. Once the applicable grace period has expired and the contract is no longer effective, the Tenant is no longer selectable.

### Mandatory exclusions

A Tenant in any of the following general lifecycle states is not selectable, regardless of whether a current contract or grace period exists:

- `PendingActivation`
- `Suspended`
- `Archived`

The contract condition cannot override a disallowed Tenant lifecycle state. Likewise, an `Active` Tenant without an effective contract for the requested product is not selectable.

### Selector evaluation and outcome

- The selector is scoped to the SaaS product making the request; only that product's effective Tenant–Product relationship is evaluated.
- The result contains only Tenants satisfying both mandatory conditions.
- A Tenant becoming `Active` does not make it selectable without an effective contract for that product.
- A contract becoming effective or entering an applicable grace period does not make a non-`Active` Tenant selectable.
- A lifecycle or contract change affects selector eligibility only through reevaluation of these conditions; it does not itself activate a Tenant, create/renew a contract or authorize product operations.

### Functional use case: list selectable Tenants for a SaaS product

**Actor**
- An authenticated SaaS product/deployment requesting the tenant selector, under the trusted product identity and access rules defined by the relevant security/API issues.

**Preconditions**
- The request is made against the central SaaS Tenants service.
- The requesting product is identified and authorized.
- Tenant lifecycle state and Tenant–Product contract status are available for evaluation.

**Main flow**
1. The product requests the list of Tenants selectable for its product.
2. Tenants evaluates each candidate's general lifecycle state.
3. Tenants excludes every candidate not in `Active`.
4. For each remaining candidate, Tenants evaluates whether an effective contract exists for the requesting product, treating an applicable grace period as effective.
5. Tenants returns only candidates satisfying both conditions.

**Result and invariants**
- The product receives only selectable Tenants for its own product.
- The central SaaS catalogue remains unique; this rule does not introduce product-specific catalogues.
- Tenant lifecycle and contract lifecycle remain independent.
- Selector visibility is not an authorization grant for unrelated operations and does not replace operation-time validation.

**Excluded and boundary outcomes**
- `PendingActivation`, `Suspended` and `Archived` Tenants are omitted even when a contract is current or in grace.
- An `Active` Tenant without an effective contract for the requesting product is omitted.
- A future, not-yet-effective contract does not qualify.
- An expired contract outside its applicable grace period does not qualify.
- Detailed HTTP response shapes, cache invalidation, consistency windows and authorization enforcement remain assigned to the relevant technical issues; this decision does not prescribe their implementation.

## Expected functional capabilities

1. Initiate SaaS Tenant registration through company self-registration or authorized KUKULCAN-assisted registration; complete and consult assisted dossiers under the approved responsibility and access rules.
2. Maintain a Tenant in the central SaaS catalogue.
3. Maintain explicit Tenant–Product contracts and independent validity periods.
4. Search the central SaaS Tenant catalogue by legal name and legal identifiers, and consult an individual Tenant by immutable TenantId, within the applicable authorized administrative scope.
5. Administer approved Tenant location changes and recalculate active grace periods when authorized.
6. Apply contract lifecycle transitions only when the approved business invariants permit them.
7. Preserve immutable historical evidence for lifecycle transitions and recalculations.
8. Resolve and administer the single configured Tenant locally in On-Premises mode.

These are approved functional requirements, not claims that the corresponding endpoints or runtime behavior are already implemented.

## Technical decisions deliberately deferred

The following are not open functional decisions in Issue #4; they are implementation/design contracts for downstream issues:

- Provider-neutral logical identifiers, keys, foreign keys, unique constraints and indexes: Issue #8 (approved; see the relational model). Provider-specific mapping and migrations: Issue #9.
- Tenant identity attributes, lifecycle model outside the Tenant–Product contract rules, uniqueness and retention: Issue #5.
- Service-to-service authentication, trusted Product identity, authorization scopes and enforcement: Issues #10 and #11.
- HTTP routes, DTOs, error codes, idempotency, concurrency and retry semantics: Issues #10–#12.
- Audit storage schema, retention, integrity controls and event transport: Issue #12.
- Authoritative holiday-data providers, ingestion, versioning and operational refresh process: relevant technical/operational issues.
- UPGRADES repository protocol, package verification, paid entitlement validation, installation, restart and rollback behavior: relevant technical/operational issues.

## Conceptual functional flow

Authorized request → authenticate caller → resolve Product/Deployment boundary → authorize operation → validate business invariants → persist change → record immutable audit evidence → return versioned response.

---


## Tenant administration functional use cases — Issue #6

The following use cases consolidate the SaaS Tenant administration procedures approved in the Tenant Identity, Lifecycle and Retention specification. They do not introduce new lifecycle states, permissions, authorization scopes, endpoint names or persistence contracts.

### Use case: search the central SaaS Tenant catalogue

**Actors**
- Primary: an authorized KUKULCAN administrator responsible for SaaS Tenant catalogue administration.

**Preconditions**
- The operation targets the central SaaS Tenant catalogue.
- The administrator has an authenticated and authorized administrative context for catalogue search.
- At least one supported search criterion is supplied: the company's legal name or a legal identifier recorded for the Tenant. Where an identifier depends on an issuing jurisdiction, that jurisdiction is part of interpreting the criterion.

**Main flow**
1. The administrator submits a catalogue search using the legal name, one or more legal identifiers, or a combination of those criteria.
2. The service combines all supplied criteria using AND by default: every supplied criterion must match the same Tenant record. OR semantics apply only when the caller explicitly requests OR. Within each criterion, the service uses partial matching for the company legal name and exact matching after the applicable normalization for each legal identifier. Identifier interpretation and normalization remain jurisdiction-aware and follow the Tenant identity specification.
3. The service returns the Tenant records matching the supplied criteria within the administrator's authorized catalogue scope.
4. The administrator distinguishes a single match from multiple candidate records and may proceed to the individual Tenant consultation use case using the selected immutable TenantId.

**Results and invariants**
- Multiple supplied criteria are combined using AND by default; a Tenant is returned only if every supplied criterion matches that same record. OR semantics are permitted only when explicitly requested.
- Legal-name criteria match partial occurrences; a full legal name may therefore return multiple candidates.
- Legal-identifier criteria match only when the normalized submitted identifier exactly equals the normalized identifier recorded for the same applicable jurisdiction; substring or approximate identifier matches are not accepted.
- Search is a read-only discovery operation; it does not create, modify, activate, suspend, reactivate or archive a Tenant.
- Search does not merge candidate records or resolve a suspected duplicate. Duplicate assessment remains governed by the dedicated identity-review use case.
- The central SaaS catalogue remains the sole authoritative source; no product-local or client-local shadow catalogue is searched as a substitute.
- Results expose only the information permitted for the administrator's catalogue-search purpose under the approved identity-dossier access and data-minimization rules. Documentary evidence is not implicitly disclosed by a catalogue search.

**Failures and exceptional outcomes**
- If no Tenant matches, the outcome is an empty search result; no Tenant is created and no identity is inferred.
- If multiple Tenants match, all qualifying candidates remain distinct; the service does not choose, merge or substitute one automatically.
- If no supported criterion is supplied or a criterion is invalid for its declared jurisdiction, the search is rejected as an invalid search request without changing catalogue state.
- If the caller lacks the required administrative authority or the central catalogue is unavailable, no search result is asserted; detailed authorization, transport and dependency-failure contracts remain assigned to their technical issues.

### Use case: consult an individual SaaS Tenant by TenantId

**Actors**
- Primary: an authorized KUKULCAN administrator responsible for SaaS Tenant administration.

**Preconditions**
- The operation targets the central SaaS Tenant catalogue.
- The administrator has an authenticated and authorized context for the requested consultation.
- The immutable TenantId of the requested Tenant is supplied.

**Main flow**
1. The administrator requests the individual Tenant identified by TenantId.
2. The service resolves that identifier against the central SaaS catalogue.
3. If the Tenant exists and is within the administrator's authorized scope, the service returns its individual administrative record and the information permitted for that consultation purpose.
4. The administrator may proceed to a separately authorized maintenance or lifecycle use case; consultation itself does not perform those operations.

**Results and invariants**
- TenantId identifies one individual Tenant and is never replaced by a legal name, tax identifier, search result or another TenantId.
- Consultation is read-only and does not change Tenant identity, lifecycle state, contracts, administrative situations or historical evidence.
- The returned information is limited by the approved purpose, confidentiality and data-minimization rules. Access to documentary evidence remains subject to its separate controls.

**Failures and exceptional outcomes**
- An unknown TenantId produces a missing-resource outcome. The service does not create a Tenant, infer an identity from company data or return a different Tenant.
- An invalid TenantId produces a validation failure without changing catalogue state.
- A caller without the required authority receives no Tenant information; exact disclosure-safe error and HTTP behavior remain assigned to the security and HTTP contracts.
- If the central catalogue is unavailable, the service does not fabricate or serve a substitute local SaaS Tenant record.

### Use case: maintain SaaS Tenant legal identity information

**Actors**
- Primary: an authorized KUKULCAN administrator responsible for Tenant identity maintenance.
- Supporting: the Tenant's accredited legal representative or authorized contact; an authorized reviewer where the change requires review.

**Preconditions**
- The Tenant exists in the central SaaS catalogue and is identified by its immutable TenantId.
- The caller has a verified administrative identity and the operation-specific authority required for the change.
- Submitted information and evidence are available for the applicable jurisdiction and legal form.

**Main flow**
1. The administrator retrieves the Tenant identity dossier within the authorized scope.
2. The administrator identifies the requested change and applicable jurisdictional validation rules.
3. Submitted values are validated syntactically and semantically. Original official values and normalized comparison values are preserved separately where applicable.
4. The administrator checks coherence among jurisdiction, legal form, identifiers, registry records, representation and documentary evidence.
5. The change is accepted only when required evidence and review conditions are satisfied.
6. The service records a new version with previous/new values, provenance, supporting evidence, responsible actor, UTC timestamp and applicable effective period.
7. A material change or discrepancy opens the relevant administrative review; any restriction is limited to the affected operations and documented scope.

**Results and invariants**
- TenantId remains unchanged.
- Previous values and provenance remain reconstructable; corrections never overwrite historical records.
- A legal-name, address, legal-form, tax/registry-identifier or representative change does not by itself create a new Tenant or change its lifecycle state.
- Complementary-data changes do not require legal review unless they reveal a material discrepancy.

**Failures and exceptional outcomes**
- Missing, illegible, contradictory or unverifiable mandatory evidence leaves the request pending information or review.
- Invalid or incoherent values are marked for correction or review; they do not automatically change Tenant lifecycle state.
- Suspected succession, merger, division, transformation or extinction follows the applicable specific administrative case. Identity, contracts, users, permissions and data are not transferred automatically.
- An unknown TenantId produces a missing-resource outcome without creating or changing a record.

### Use case: review and resolve a suspected duplicate Tenant identity

**Actors**
- Primary: an authorized KUKULCAN identity-review administrator.
- Supporting: the Tenant's accredited representative or authorized contact when clarification or evidence is required.

**Preconditions**
- A possible duplicate has been detected using jurisdiction-aware legal identifiers and their issuing jurisdiction.
- Candidate Tenant records and evidence are available within the reviewer's authorized scope.

**Main flow**
1. The service or administrator records the possible match and opens or associates an IdentityDuplicateReview administrative situation.
2. The reviewer compares official identifiers, original and normalized values, issuing jurisdictions and documentary evidence.
3. The reviewer requests clarification or additional evidence when necessary.
4. The reviewer records whether the records represent the same legal identity, distinct identities or an unresolved case.
5. The reviewer documents the legal/factual basis, evidence, actor, UTC timestamp and outcome.
6. Any resulting correction or continuity action follows its own approved procedure and preserves both records' histories.

**Results and invariants**
- A suspected match creates an alert or administrative review; it never triggers automatic merge, deletion, reassignment or transfer.
- Resolution is explicit and preserves original identities, evidence, decisions and historical relationships.
- Contracts, users, permissions and business data are not transferred automatically.

**Failures and exceptional outcomes**
- Inconclusive evidence leaves the review unresolved and retains applicable scoped restrictions, if any.
- A missing candidate Tenant is treated as a missing resource; no substitute identity is created.
- Concurrent review or correction cannot overwrite a newer decision; the stale operation must be re-evaluated.
- Exact conflict response and HTTP representation remain governed by the downstream HTTP contract.

### Use case: review, authorize and execute SaaS Tenant activation

**Actors**
- Requester: a verified KUKULCAN administrator with Tenants.Activation.Request.
- Reviewer: a verified KUKULCAN administrator with Tenants.Activation.Review.
- Authorizer: a verified KUKULCAN administrator with Tenants.Activation.Authorize, distinct from the requester.
- Executor: the central Tenants service.
- Information provider: the Tenant or its accredited representative when additional information is required.

**Preconditions**
- The Tenant exists in the central SaaS catalogue in PendingActivation.
- The dossier contains the legally applicable identity, tax/registry, representation and administrative-contact information and evidence.
- The requester is authorized; requester, reviewer and authorizer responsibilities remain separated.

**Main flow**
1. The requester submits the activation request and available dossier.
2. The service records provenance, contributor and UTC timestamp for each supplied item.
3. Missing mandatory information leaves the request in PendingInformation; otherwise it advances to PendingReview.
4. The reviewer checks legal identity, legal/tax consistency, existence/registration, representation and current authority, possible duplicates, administrative/legal blockers, completeness, validity and evidence sufficiency.
5. Missing or unclear information returns the request to PendingInformation; satisfactory review advances it to PendingAuthorization. The reviewer records checks, evidence and result.
6. The authorizer independently rechecks the review, evidence, Tenant state, pending archival, blockers, incompatible situations and current representation authority.
7. The authorizer approves or rejects the exact Tenant/request. Approval sets the request to Authorized but does not activate the Tenant.
8. Immediately before commit, the service revalidates the source state and all execution conditions.
9. The service atomically changes PendingActivation to Active, records the transition and sets the request to Executed.

**Results and invariants**
- The activation event references the request, review and authorization.
- Activation does not create a Tenant–Product contract, product permission, user or business relationship.
- Activation and product contracting remain independent.
- A committed activation is not rolled back because a later notification or dependent effect fails; that effect is reconciled idempotently.

**Failures and exceptional outcomes**
- Missing mandatory information/evidence leaves the request in PendingInformation.
- Rejection, withdrawal or NotExecutable does not change Tenant lifecycle state.
- A requester cannot authorize their own request.
- Pending archival, unresolved blockers, incompatible administrative situations or changed source state prevent execution.
- Failure before commit leaves the Tenant in PendingActivation; failure after commit preserves activation and records the dependent effect for reconciliation.
- A repeated operation identifier must not create a second transition or duplicate effects.

### Use case: suspend a SaaS Tenant

**Actors**
- Requester: an authorized KUKULCAN administrator.
- Reviewer/authorizer: a different verified KUKULCAN administrator with the operation-specific authorization permission.
- Executor: the central Tenants service.
- For critical isolation incidents only: the approved automatic response process.

**Preconditions**
- Ordinary suspension: the Tenant exists in the central catalogue and is Active.
- A reason, evidence and one approved principal cause are available: CONTRACT_BREACH, NON_PAYMENT, FRAUD, SECURITY_RISK, LEGAL_REQUIREMENT, REGULATORY_BREACH or OTHER. OTHER requires an explanatory description.
- Automatic suspension: a critical cross-Tenant isolation incident exists and the originating Tenant is identified unambiguously.

**Main flow**
1. For ordinary suspension, the requester submits a documented request identifying Tenant, cause, reason and evidence.
2. A distinct authorized administrator reviews and expressly authorizes it.
3. Immediately before execution, the service revalidates current Tenant state and blockers.
4. The service atomically changes Active to Suspended and records actor/process, incident or request, evidence, cause and UTC timestamp.
5. Active Tenant–Product contracts are administratively cancelled under their independent rules; records and history are retained.
6. Incompatible ordinary pending requests are resolved or closed as NotExecutable; a pending archival request remains subject to its independent review.

**Results and invariants**
- Suspension does not delete the Tenant, users, historical relationships, obligations or evidence.
- Suspension and dependent contract effects are auditable and idempotently reconcilable.
- Automatic suspension is limited to the approved critical-isolation condition.

**Failures and exceptional outcomes**
- Ordinary suspension is invalid unless the current state is Active.
- The requester cannot authorize their own request.
- An unattributed systemic incident, or an incident whose originating Tenant cannot be identified reliably, must not automatically suspend a Tenant.
- A stale or concurrent request cannot apply against an obsolete Tenant state.
- A committed suspension is not silently reversed if a dependent contract effect fails; the incomplete effect is reconciled.

### Use case: reactivate a suspended SaaS Tenant

**Actors**
- Requester: the Tenant through an accredited legal representative, or an authorized KUKULCAN administrator.
- Reviewer and authorizer: verified KUKULCAN administrators with applicable authority, distinct from the requester.
- Executor: the central Tenants service.

**Preconditions**
- The Tenant exists and is Suspended.
- The request identifies the Tenant and the specific suspension being addressed.
- The original suspension cause has been resolved and supporting evidence is available.

**Main flow**
1. The requester submits a reactivation request and evidence addressing the original suspension.
2. KUKULCAN explicitly reviews the request and its evidence. An authoritative verifier confirms that the original cause is resolved and every evidence reference is valid; the reviewer also examines legal/administrative blockers, critical incidents and required security/isolation verification.
3. If suspension followed an automatic critical-isolation incident, the investigation must be complete, remediation evidenced and isolation/security controls verified.
4. A distinct authorized administrator expressly authorizes reactivation.
5. Immediately before execution, the service repeats cause/evidence verification and revalidates Tenant state, critical incidents, legal/administrative blockers and security/isolation conditions.
6. The service atomically changes Suspended to Active and records request, review, authorization, evidence and historical events in the same transaction. If a cause/evidence check or blocker fails, the Tenant remains Suspended and the request becomes NotExecutable.

**Results and invariants**
- Reactivation restores the general Tenant lifecycle state only.
- It does not automatically restore cancelled contracts, grace periods or prior product entitlements; each contract is evaluated under its own rules.

**Failures and exceptional outcomes**
- A Tenant not in Suspended cannot be reactivated through this procedure.
- An unresolved original cause, pending critical incident, legal/administrative blocker or incomplete security verification prevents authorization.
- A new incident or blocker detected before execution makes the request non-executable.
- A concurrent transition or stale source state is rejected without a partial lifecycle change.

### Use case: archive a SaaS Tenant

**Actors**
- Requester: the Tenant through an accredited legal representative, or an authorized KUKULCAN administrator.
- Reviewer: a verified KUKULCAN administrator.
- Authorizer: a verified KUKULCAN administrator distinct from the requester.
- Executor: the central Tenants service.

**Preconditions**
- The Tenant exists in the central catalogue and is PendingActivation, Active or Suspended.
- The request identifies the Tenant, reason and supporting authority.
- The reviewer can inspect contracts, obligations, open procedures, legal circumstances, in-flight operations, investigations and suspension incidents.

**Main flow**
1. The requester submits the archival request with reason and supporting authority.
2. The reviewer examines obligations, contracts, pending lifecycle requests, legal restrictions, investigations, in-flight operations and relevant incidents.
3. Conflicting activation, reactivation or suspension requests are expressly resolved.
4. A distinct authorized administrator expressly approves archival.
5. Immediately before execution, the service revalidates source state, authorization, blockers, Legal Holds and incompatible operations.
6. The service atomically changes the Tenant to Archived and records related request/review/authorization and incident references.
7. Active and future Tenant–Product contracts are irrevocably cancelled under approved contract rules; histories and outstanding obligations remain.

**Results and invariants**
- Archived is terminal and irreversible; no transition out of it is permitted.
- TenantId, legal identity history, users, historical relationships, obligations, audit records and legally retained evidence are not deleted.
- Outstanding financial obligations alone do not prevent archival unless an express legal or administrative prohibition applies.
- Archival does not itself perform data disposition; retention and Legal Hold rules remain applicable.

**Failures and exceptional outcomes**
- Archival from Archived is not available.
- A Legal Hold, express legal/administrative prohibition, invalid authorization or unresolved incompatible operation blocks execution within its applicable scope.
- A Tenant suspended after a critical-isolation incident may be archived without reactivation only after the related investigation and impediments have been reviewed.
- A stale source state or concurrent transition prevents commit; no partial archival is reported.

### Use case: manage a SaaS Tenant legal-capacity or representation case

**Actors**
- Primary: an authorized KUKULCAN administrator responsible for the administrative case.
- Supporting: the Tenant's accredited representative, competent official sources and authorized legal/identity reviewers.

**Preconditions**
- A material event or discrepancy suggests dissolution, liquidation, insolvency, extinction, loss of authorization, legal succession or loss/modification of legal capacity.
- The Tenant and triggering evidence can be identified.

**Main flow**
1. The administrator opens a specific administrative case and records trigger, scope, owner, evidence and status.
2. The administrator verifies the legal situation using relevant official sources and legally valid documentation.
3. The case distinguishes legal situations with different effects; it does not presume dissolution, liquidation, extinction and succession are equivalent.
4. The administrator identifies the person legally entitled to represent the entity and records authority, scope and validity.
5. If no valid representative is evidenced, the case records LegalRepresentationPending.
6. The responsible reviewer records legal basis, evidence, actors, UTC timestamps, outcome and effects on identity history and affected operations.
7. If legally evidenced extinction justifies archival, a separate archival request, review, authorization and execution is initiated.

**Results and invariants**
- The administrative case is independent of Tenant lifecycle state and does not itself activate, suspend or archive the Tenant.
- Restrictions are limited to operations affected by the unresolved legal or representation issue and are recorded with basis and scope.
- Existing contractual, financial and legal obligations remain preserved.
- Legal succession or transformation does not silently transfer TenantId, contracts, users, permissions or data.

**Failures and exceptional outcomes**
- Unavailable external sources are recorded as unavailable, not as proof of falsity or extinction.
- Insufficient or contradictory evidence leaves the case unresolved and may block only affected operations.
- A suspected legal event does not trigger an automatic lifecycle transition.
- A missing Tenant or case identifier produces a missing-resource outcome without creating a replacement case.

## On-Premises initial configuration and local administration

On-Premises uses a single installation-bound Tenant identity. This procedure is independent of the central SaaS catalogue and does not apply SaaS lifecycle states or central administrative situations.

### Use case: configure the single Tenant during On-Premises installation

**Actors**
- Primary: the customer or its authorized installation administrator.
- Supporting: the KUKULCAN product installation process.

**Preconditions**
- The installation is explicitly configured for On-Premises mode.
- The installation administrator is authorized to provide company identity information required for the local installation.
- Local persistence and protected configuration mechanisms required by the product are available.

**Main flow**
1. The installer establishes deployment mode as On-Premises; it does not infer or automatically switch the mode.
2. The installation administrator provides the company identity information required to identify the local Tenant.
3. The installation validates the information for completeness and consistency under applicable product installation rules.
4. The installation generates a GUID/UUID TenantId for this installation.
5. The installation stores and protects the Tenant identity in the local installation authority.
6. The installation verifies that exactly one Tenant is configured and that login input cannot select or override it.
7. The application resolves Tenant context from protected local configuration.

**Results and invariants**
- Exactly one Tenant exists for the On-Premises installation.
- TenantId is permanent, immutable, installation-specific and never reused or transferred.
- Local identity is independent from any SaaS Tenant for the same company and from identities in other On-Premises installations.
- Resolution and administration remain local; ordinary operation requires neither Internet access nor the central Tenants service.
- Login does not present a Tenant selector.

**Failures and exceptional outcomes**
- Installation must not complete with zero or more than one configured Tenant.
- Invalid or incomplete identity input prevents successful completion until corrected.
- A TenantId collision or failure to persist/protect the generated identity prevents installation completion; no central SaaS identity is substituted.
- If local identity cannot be resolved or validated after installation, the application fails safely rather than accepting a TenantId from login input.
- Exact installer screens, local storage technology, cryptographic protection and recovery remain technical/operational contracts.

### Use case: consult and administer the local On-Premises Tenant

**Actors**
- Primary: an authorized customer-side On-Premises administrator.
- Supporting: the local application and protected installation configuration.

**Preconditions**
- The installation is explicitly in On-Premises mode.
- Exactly one local Tenant is configured and its identity can be resolved.
- The administrator is authenticated and authorized under the product's local administration/security contracts.

**Main flow**
1. The administrator opens the local Tenant administration view.
2. The application resolves the Tenant from protected local configuration; the administrator does not choose a Tenant from a catalogue.
3. The application displays locally stored identity/configuration information within the administrator's authorized scope.
4. The administrator submits an allowed correction or update to local Tenant information.
5. The application validates the change and records previous/new values, responsible actor, UTC timestamp and supporting evidence where applicable.
6. The local configuration is updated without changing TenantId.
7. Subsequent application operations continue resolving the same single local Tenant.

**Results and invariants**
- Local administration does not call central SaaS Tenants and does not require Internet access.
- The installation continues to have exactly one Tenant.
- TenantId cannot be changed, reassigned or selected through login.
- SaaS lifecycle states, central activation/suspension/reactivation/archival, Tenant–Product contracts and central administrative situations do not govern this local identity.
- Local administration does not create a SaaS Tenant or synchronize/merge identities with the central catalogue.

**Failures and exceptional outcomes**
- Missing, corrupt or ambiguous local Tenant configuration causes safe failure; the application does not infer a replacement identity.
- An unauthorized administrator cannot read or modify protected Tenant configuration.
- An invalid update is rejected without partially changing local identity.
- A failed write preserves the last valid configuration and reports that the requested change was not completed.
- Exact local administrator roles, authorization scopes, storage protection, backup and recovery remain technical contracts of the On-Premises host.

## Functional validation, conflict and missing-resource scenarios

These scenarios define functional outcomes and invariants. They do not assign HTTP status codes, response-envelope fields or public error-message keys; those remain governed by downstream HTTP and error contracts.

### Validation failures

- **Missing mandatory information:** the affected registration or administrative request remains in PendingInformation; it cannot advance to authorization or execution while a mandatory requirement remains unresolved.
- **Invalid jurisdictional value:** reject or return the affected field for correction using versioned rules applicable to country, jurisdiction and legal form. Preserve the submitted value and provenance where it forms part of dossier history.
- **Contradictory identity data:** mark the discrepancy for correction or administrative review. Do not silently normalize away the conflict or change Tenant lifecycle state.
- **Insufficient, illegible or unverifiable evidence:** keep the affected request pending information; identify each missing or unresolved requirement individually.
- **Legally inapplicable field:** record it as not applicable with a documented jurisdictional reason; do not require data that does not legally exist for the entity.
- **Invalid actor or insufficient authority:** do not execute the operation. Record the security/authorization outcome according to the applicable audit contract; do not change Tenant state.
- **Invalid operation for deployment mode:** reject a central SaaS lifecycle operation when addressed to an On-Premises identity, and reject local-only resolution assumptions when the installation is SaaS. Do not switch deployment mode automatically.

### Conflicts and concurrency

- **Duplicate Tenant identity:** a possible match produces an alert or IdentityDuplicateReview; it does not automatically merge, delete, reassign or transfer records.
- **Duplicate open request:** at most one open request of the same operation type may exist for a Tenant. A concurrent duplicate submission must not create a second open request.
- **Invalid lifecycle transition:** reject transitions outside the approved matrix, including activation outside PendingActivation, suspension outside Active, reactivation outside Suspended and any transition out of Archived.
- **Stale source state:** revalidate Tenant state, authorization and blockers immediately before commit. If another operation changed the source state, reject the stale operation without a partial transition.
- **Concurrent authorization or execution:** request, review and authorization remain separate; the requester cannot authorize their own request. Authorization is bound to the exact Tenant and request and cannot be reused or executed more than once.
- **Overlapping Tenant–Product periods:** reject a contract creation or duration change that would overlap another period for the same Tenant–Product pair; preserve original dates and duration.
- **Repeated operation identifier:** return the recorded outcome or reconcile the existing operation without duplicate transitions, contract effects or audit events.
- **Conflicting pending lifecycle requests:** explicitly resolve or close incompatible requests under the applicable procedure; an unrelated request must not silently change Tenant state.

### Missing resources

- **Unknown TenantId:** return a missing-Tenant outcome. Do not create a Tenant, infer an identity from company data or substitute another Tenant.
- **Unknown request identifier:** return a missing-request outcome. Do not execute, authorize, withdraw or modify a different request as fallback.
- **Unknown contract or period identifier:** return a missing-contract/period outcome. Do not create, cancel or modify another period implicitly.
- **Unknown location or territorial code:** reject the requested location change when country/territory and its relationship cannot be verified in the supported current or historical catalogue.
- **Unknown evidence reference:** keep the affected requirement unresolved; do not treat an absent document or registry reference as satisfactory evidence.
- **Resource outside caller scope:** do not disclose or modify it. The distinction between missing and forbidden responses is a security/API contract and must be specified there without weakening Tenant isolation.

### Dependency and recovery outcomes

- **Central SaaS Tenants unavailable before host startup:** the SaaS host must not complete startup or enable the application and must display the approved service-unavailable screen.
- **Central SaaS Tenants unavailable after startup:** operations requiring authoritative Tenant resolution or validation fail safely. A consumer must not create a substitute identity or treat stale cache as authoritative authorization.
- **Unrelated operation during outage:** it may continue only when Tenant isolation, security and consistency remain intact and its operation contract explicitly permits it.
- **Recovery after outage:** dependent operations revalidate against the central authority; incomplete effects are reconciled idempotently without inventing a lifecycle transition.
- **On-Premises operation during central outage:** local Tenant resolution and administration continue without contacting the central service or requiring Internet access.

### Common response and implementation boundary

- Every rejected or incomplete operation leaves the affected Tenant, contract and request consistent with approved invariants; no partial success is reported.
- Every committed state transition and administrative decision retains its required historical/audit evidence.
- Functional outcomes are independent from transport mapping. Exact HTTP status codes, error codes, response schema, localization keys, correlation behavior, retry policy and information-disclosure rules remain assigned to HTTP/security/audit contracts.
- These use cases describe approved or directly derived functional behavior. They do not claim that business endpoints, authentication, installation tooling or the remaining catalogue/evidence persistence and runtime enforcement have been implemented.
