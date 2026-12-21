# Functional Model and Lifecycle

**Document version:** 1.0.4
**Status:** Issue #4 functional decisions approved; detailed technical contracts remain assigned to downstream issues
**Last updated:** 2026-12-21

## Functional responsibility

The service owns the central SaaS company catalogue and the Tenant–Product contract relationship. It exposes controlled operations for tenant discovery, subscription availability, location administration and contractual lifecycle administration. Tenants does not manage end-user accounts, credentials, memberships, roles, permissions, sessions or product business data.

## Approved deployment principles

- Deployment mode is explicit per installation: SaaS or On-Premises. It is never inferred or switched automatically.
- SaaS has one central authoritative company catalogue. Product-local shadow catalogues and substitute tenant identities are prohibited.
- On-Premises has exactly one locally configured Tenant per installation. That Tenant identity is independent from any SaaS Tenant belonging to the same real-world company and from Tenant identities in other On-Premises installations.
- A SaaS host must verify central Tenants availability before completing startup. If unavailable, it must not enable the application and must display a Tenants-unavailable error screen.
- A Tenants outage after successful startup follows the approved runtime fail-safe policy. Detailed operation rules are defined in ARCHITECTURE.md and the relevant contracts.
- SaaS login presents username, password and a tenant selector. On-Premises login presents username and password only; tenant context comes from protected local installation configuration.
- Product, Deployment and Tenant are distinct identity dimensions. Their approved relationships and cardinalities are defined below; exact identifiers, relational constraints and enforcement contracts remain assigned to downstream issues.

## Approved Product, Deployment and Tenant model — Issue #4

### SaaS tenant catalogue and product subscriptions

- KUKULCAN operates one central Tenants service and one authoritative SaaS catalogue of companies. A Tenant represents a company, not a product-specific copy.
- A company may contract one or several KUKULCAN applications.
- An explicit Tenant–Product subscription/contract determines whether the company is available in that product. Each product's tenant selector shows only companies that have contracted that product.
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

The reverse cardinality from an On-Premises Tenant to its installations is not constrained by this decision. These are logical architecture cardinalities; physical keys, foreign keys, uniqueness constraints and provider-specific representation belong to Issues #8 and #9.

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
- Grace lasts five working days. Saturdays, Sundays and applicable official holidays are excluded.
- The calendar is determined by the Tenant's registered location: Spain uses national and autonomous-community holidays; Mexico uses national and state holidays; the United States uses federal and state holidays.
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
- A country or territory marked inactive, retired or removed from the current catalogue remains selectable in a new request if its code and territorial relationship can still be verified in the historical catalogue.
- Catalogue deactivation does not change an existing Tenant location, invalidate historical records or trigger a grace recalculation.
- Each location-change history record preserves the previous and new country and territory names and codes as they existed at the time of the change, even if the current catalogue later changes those names or codes.
- Each change records the date and time, requester, authorizer, decision and applicable reason. A pending, rejected or withdrawn request must not be confused with an authorized effective location change.

### Grace recalculation after an authorized location change

- KUKULCAN's authorization of a location change expressly includes authorization to recalculate every grace period that is still active across all products. The location-change authorization and the recalculation authorization are distinct decisions and must be identified separately in the audit history, even though they are granted together in the same resolution.
- Every affected active grace period is recalculated from its first day using exclusively the newly authorized location's territorial calendar, including days before the location change's effective date. Both the recalculated start date and end date must be determined using that calendar.
- The recalculated end/block date may advance or be delayed. The previous location and calendar remain part of the audit evidence.
- A location change does not restore access or alter contract states for a Tenant that already lost access before the location change. Only grace periods still active at the effective date are recalculated.
- Each recalculation history entry preserves: previous grace start and end dates; newly calculated start and end dates; country and territory used for each calculation; recalculation date; affected Tenant–Product contract period; reason; and reference to the authorized location change.
- An external update to an official holiday calendar affects new calculations and expressly authorized recalculations only. It never changes an in-progress grace period automatically.

## Dates, calendars and audit semantics

- Functional contract, cancellation, location-effective and grace-boundary dates are natural dates without a time component. They are interpreted using the local date context of the Tenant's registered country/location to account for differences between countries.
- Audit events that explicitly require date and time (for example, who requested, authorized, rejected or withdrew a location change) retain their event timestamp as audit metadata. This does not turn contractual effective dates or grace calculations into time-of-day calculations.
- Working days exclude Saturdays, Sundays and applicable official holidays for the Tenant's registered territorial location.
- Calendar updates do not retroactively alter ongoing grace calculations unless an explicit recalculation is authorized. An authorized location change expressly includes recalculation authorization for all grace periods still active at the effective date; both authorizations remain separately identifiable in the audit history.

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
| Product | A KUKULCAN application that a company may contract | Identity distinct; exact attributes pending |
| Deployment | One shared deployment per SaaS product, or an independent On-Premises installation | Logical behavior approved; identifiers pending |
| Tenant | A company with one global identity in the central SaaS catalogue; one installation-specific identity On-Premises | Identity boundaries approved; keys and constraints pending |
| Tenant–Product contract | Explicit relationship and independent validity periods indicating which products a company has contracted | Functional lifecycle approved; persistence model pending |
| Location-change request | Tenant request requiring KUKULCAN authorization | Functional lifecycle and audit requirements approved |
| Contract transition/audit record | Immutable evidence of a state transition or lifecycle operation | Required fields and events approved; technical schema/retention pending |
| Territorial calendar | Official working-day calendar determined by Tenant location | Functional rules approved; data source and update operations pending |

## Expected functional capabilities

1. Register and maintain a Tenant in the central SaaS catalogue.
2. Maintain explicit Tenant–Product contracts and independent validity periods.
3. Retrieve tenant information within an authorized product/deployment scope through the HTTP API.
4. Administer approved Tenant location changes and recalculate active grace periods when authorized.
5. Apply contract lifecycle transitions only when the approved business invariants permit them.
6. Preserve immutable historical evidence for lifecycle transitions and recalculations.
7. Resolve and administer the single configured Tenant locally in On-Premises mode.

These are approved functional requirements, not claims that the corresponding endpoints or runtime behavior are already implemented.

## Technical decisions deliberately deferred

The following are not open functional decisions in Issue #4; they are implementation/design contracts for downstream issues:

- Physical identifiers, keys, foreign keys, unique constraints, indexes and provider-specific representation: Issues #8 and #9.
- Tenant identity attributes, lifecycle model outside the Tenant–Product contract rules, uniqueness and retention: Issue #5.
- Detailed provisioning and tenant use cases: Issue #6.
- Service-to-service authentication, trusted Product identity, authorization scopes and enforcement: Issues #10 and #11.
- HTTP routes, DTOs, error codes, idempotency, concurrency and retry semantics: Issues #10–#12.
- Audit storage schema, retention, integrity controls and event transport: Issue #12.
- Authoritative holiday-data providers, ingestion, versioning and operational refresh process: relevant technical/operational issues.
- UPGRADES repository protocol, package verification, paid entitlement validation, installation, restart and rollback behavior: relevant technical/operational issues.

## Conceptual functional flow

Authorized request → authenticate caller → resolve Product/Deployment boundary → authorize operation → validate business invariants → persist change → record immutable audit evidence → return versioned response.

---
