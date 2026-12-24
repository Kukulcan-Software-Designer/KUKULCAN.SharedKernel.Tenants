# Tenant Identity, Lifecycle and Retention

**Document version:** 1.0.8

**Status:** Issue #5 functional decisions approved (Decisions 1–129); Issue #8 provider-neutral relational model approved; the SaaS suspension-record creation command and reactivation Domain/Application/persistence workflow are implemented; Auth permission, evidence verification and live eligibility adapters remain fail-closed, and trusted HTTP endpoints and the suspension request/approval workflow remain pending; other lifecycle workflows remain assigned to downstream increments

**Last updated:** 2026-12-24

## Document revision history

| Version | Date | Description |
|---|---|---|
| 1.0.0 | 2026-12-22 | Initial consolidated specification of approved Tenant identity, lifecycle, activation, suspension, reactivation, archival, historical integrity and retention decisions for Issue #5. |
| 1.0.1 | 2026-12-22 | Made minimum identity dossier fields individually traceable and expanded verifiable requirements for natural-person business owners. |
| 1.0.2 | 2026-12-22 | Made approved Decision 112 explicitly traceable through individually numbered activation blockers and jurisdiction-specific activation data classifications. |
| 1.0.3 | 2026-12-22 | Made approved Decisions 113 and 114 explicitly traceable; clarified historical reconstruction of legal identity at any past instant. |
| 1.0.4 | 2026-12-22 | Made approved Decisions 115 and 116 explicitly traceable through legal-capacity case handling and identity-data quality/coherence requirements. |
| 1.0.5 | 2026-12-22 | Made approved Decisions 117 and 118 explicitly traceable across identity-dossier access/confidentiality and retention/disposition controls. |
| 1.0.6 | 2026-12-23 | Clarified the Issue #8 provider-neutral relational design boundary and the remaining Issue #9 provider-specific implementation ownership. |
| 1.0.7 | 2026-12-24 | Records the reactivation request/review/authorization/execution Domain and Application slice, its persistence records, and the explicit fail-closed Auth/eligibility and pending HTTP/suspension-workflow boundaries. |
| 1.0.8 | 2026-12-24 | Records the transactional SaaS suspension command, evidence-verification port, KUKULCAN review gate, independent authorization and execution-time evidence/blocker revalidation; production adapters and trusted HTTP endpoints remain pending. |

## 1. Purpose, scope and normative status

This document consolidates the approved functional decisions for GitHub Issue #5, **Specify tenant identity, lifecycle and status rules**. It defines observable business requirements and invariants; it is not an implementation description.

The requirements apply to the central SaaS Tenant catalogue unless a section explicitly states otherwise. The On-Premises boundary is included to prevent SaaS lifecycle rules from being applied to local installation identity.

The terms **MUST**, **MUST NOT**, **SHOULD** and **MAY** express requirement strength. A requirement marked approved describes agreed behavior, not necessarily implemented behavior.

### 1.1 Scope

- Tenant identity, uniqueness, legal identity and historical continuity.
- SaaS lifecycle states, allowed transitions and prohibited transitions.
- Activation, suspension, reactivation and archival procedures.
- Administrative situations, permissions, separation of duties and request handling.
- Identity dossier, evidence, verification and update requirements.
- Historical records, audit, retention, Legal Hold and controlled disposition.
- Availability, concurrency, idempotency, recovery and temporal consistency as they affect Tenant lifecycle integrity.

### 1.2 Responsibility boundaries

- Tenants owns the central SaaS Tenant catalogue and its lifecycle administration.
- Tenants is not an identity provider, user manager, membership authority, RBAC authority, session manager or owner of product business data. Those responsibilities remain with Auth, HostAuth and consuming products as applicable.
- SaaS consumers use the central Tenants HTTP API. They MUST NOT access Tenants persistence, tables, database credentials or persistence assemblies directly.
- Product–Tenant subscriptions and contracts are separate from the general Tenant lifecycle. Their functional rules are specified in the Issue #4 Functional Model.
- Detailed use cases beyond identity and lifecycle belong to Issue #6; the provider-neutral relational model is approved in Issue #8 and provider-specific schema/migrations belong to Issue #9; HTTP, authorization and audit transport contracts belong to Issues #10–#12.

## 2. Deployment applicability and identity boundaries

### 2.1 SaaS

- There is one central SaaS Tenants service and one authoritative company catalogue.
- A company has one global Tenant identity in that catalogue, independent of the KUKULCAN products it contracts.
- Product-local shadow catalogues, substitute identities and direct persistence access by consumers are prohibited.
- The central catalogue is the authority for SaaS Tenant identity and state.
- A SaaS host MUST verify central Tenants availability before completing startup. If unavailable, it MUST NOT enable the application and MUST display an error screen identifying the unavailable service.
- After successful startup, operations requiring authoritative Tenant resolution or validation MUST fail safely when the central service is unavailable. Cached data may be used only when the individual operation contract explicitly permits it; cache is never an authorization source or alternative authority. Unrelated operations MAY continue only when tenant isolation, security and consistency remain intact.
- Recovery resumes dependent operations against the central catalogue. A network failure does not itself change Tenant state.

### 2.2 On-Premises

- Each On-Premises installation has exactly one Tenant configured and protected during installation.
- Its Tenant identity is local to that installation. It is independent of any SaaS identity for the same real-world company and of identities in other On-Premises installations.
- Resolution and administration are local. Ordinary operation does not require Internet access or the central Tenants service.
- The Tenant cannot be selected or overridden through login input.
- SaaS lifecycle states, activation, suspension, reactivation, archival and central administrative situations do not govern the On-Premises Tenant.
- Customer-operated On-Premises responsibilities and migration boundaries remain separate from the central SaaS lifecycle. Migration does not automatically transfer TenantIds, contracts, users, permissions or data.

### 2.3 Deployment and migration requirements

**TEN-DEP-001** — The central SaaS Tenants service is independently deployable and operable and remains the sole authority for SaaS Tenant identity and lifecycle state.

**TEN-DEP-002** — SaaS consumers use the Tenants HTTP API exclusively. Direct access to its database, tables, credentials or persistence assemblies is prohibited.

**TEN-DEP-003** — A SaaS host cannot complete startup or enable the application unless central Tenants availability is verified. After startup, dependent operations fail safely during an outage; unrelated operations continue only when isolation, security and consistency remain intact.

**TEN-DEP-004** — Each On-Premises installation has exactly one protected local Tenant identity. Resolution and administration remain local and do not depend on central SaaS services or Internet access.

**TEN-DEP-005** — SaaS and On-Premises identities are independent. Migration to another deployment mode creates a destination identity under that mode's rules; it does not automatically transfer TenantIds, contracts, users, permissions, relationships or business data.

**TEN-DEP-006** — Central SaaS lifecycle procedures and administrative situations do not apply to On-Premises identity. Local installation removal is not a SaaS archival transition.

## 3. Tenant identity and invariants

### 3.1 TenantId

**TEN-ID-001** — Every Tenant MUST have a GUID/UUID TenantId.

**TEN-ID-002** — TenantId MUST be globally unique within its identity authority, permanent, immutable and never reused, reassigned or transferred to another company.

**TEN-ID-003** — A SaaS TenantId is assigned by the central Tenants service. An On-Premises TenantId is generated and protected during installation.

**TEN-ID-004** — TenantId MUST NOT encode or derive business meaning from a company name, tax identifier, registration number, country, product, deployment, location or commercial status.

**TEN-ID-005** — Changes to legal name, trade name, address, legal form, tax or registration identifiers, representation or commercial relationships MUST NOT by themselves change TenantId.

### 3.2 Company identity and uniqueness

**TEN-ID-006** — A SaaS Tenant represents one company/legal or legally recognized business identity, not one product subscription.

**TEN-ID-007** — The central SaaS catalogue MUST prevent intentional creation of multiple Tenant identities for the same company.

**TEN-ID-008** — Potential duplicates are detected using jurisdiction-aware identifiers, including the issuing country/jurisdiction and official tax identifier where applicable. Normalization MUST preserve the original official value and its provenance.

**TEN-ID-009** — A match or suspected match MUST create an alert or administrative review; it MUST NOT trigger automatic merging, deletion, reassignment or transfer of records.

**TEN-ID-010** — Duplicate resolution is an explicit administrative process. It preserves the original identities, evidence, decisions and historical relationships. Contracts, users, permissions and data are not transferred automatically.

**TEN-ID-011** — Trade names, brands, contact details and addresses are not unique identity keys.

### 3.3 Legal identity changes and continuity

**TEN-ID-012** — Legal identity attributes are versioned. Historical values, their source and their effective periods remain reconstructable.

**TEN-ID-013** — A change of legal name, address, legal form, tax identifier, registration identifier or representative does not automatically create a new Tenant or alter TenantId.

**TEN-ID-014** — Transformations, mergers, divisions, spin-offs, legal succession, dissolution, liquidation, death or incapacity of a natural-person business owner, and entities without separate legal personality require the applicable documented review and continuity rules.

**TEN-ID-015** — A legal succession or transformation MUST be supported by evidence and an explicit resolution. It MUST NOT silently transfer Tenant identity, contracts, users, permissions or data.

**TEN-ID-016** — If the legal relationship does not establish continuity of the same legal identity, a new identity may be required under the applicable registration procedure; the former identity and its history remain intact.

**TEN-ID-017** — An entity without separate legal personality is represented through the natural person or legal entity that lawfully carries on the activity and assumes the obligations. The trade name remains distinct from the legal identity.

**TEN-ID-018** — Foreign entities are assessed under their law of origin and, where applicable, the rules governing their activity in the operating jurisdiction. Translation, legalization, apostille or equivalence requirements are applied when legally required.

**TEN-ID-019** — A suspected dissolution, liquidation, insolvency, loss of authorization or loss of legal capacity opens a specific administrative review. It does not automatically change Tenant state.

### 3.4 User–Tenant relationships

**TEN-ID-020** — Tenant identity and user identity are independent. Tenants does not own user credentials or authentication.

**TEN-ID-021** — A user may be associated with multiple Tenants, and a Tenant may have multiple associated users, subject to the relevant Auth/HostAuth contracts.

**TEN-ID-022** — Association with a Tenant does not by itself grant product access, roles, permissions or authorization.

**TEN-ID-023** — Ending a user–Tenant association does not delete the user or Tenant. A later association is a new relationship with its own history.

## 4. SaaS lifecycle state model

### 4.1 States

The SaaS Tenant has exactly four lifecycle states:

| State | Meaning |
|---|---|
| `PendingActivation` | Identity registered but central activation has not been completed. |
| `Active` | Tenant is activated and eligible for applicable product relationships, subject to independent contracts and controls. |
| `Suspended` | Tenant is temporarily prevented from normal operation by an authorized or specifically approved automatic suspension. |
| `Archived` | Tenant is permanently archived; terminal and irreversible. |

On-Premises installations do not use this central SaaS lifecycle.

**TEN-LIFE-010** — The central SaaS lifecycle consists of exactly four states: `PendingActivation`, `Active`, `Suspended` and `Archived`. Request states and administrative situations are not Tenant lifecycle states.

### 4.2 Allowed transition matrix

| Current state | Target state | Permitted cause |
|---|---|---|
| `PendingActivation` | `Active` | Approved activation request, authorization and execution. |
| `PendingActivation` | `Archived` | Approved archival request, authorization and execution. |
| `Active` | `Suspended` | Authorized ordinary suspension or approved automatic critical-isolation incident response. |
| `Active` | `Archived` | Approved archival request, authorization and execution. |
| `Suspended` | `Active` | Approved reactivation request, authorization and execution. |
| `Suspended` | `Archived` | Approved archival request, authorization and execution. |

All other transitions are prohibited. In particular, `Archived` is terminal. There is no direct `PendingActivation` to `Suspended` transition and no transition out of `Archived`.

**TEN-LIFE-011** — The only permitted transitions are `PendingActivation` → `Active`, `PendingActivation` → `Archived`, `Active` → `Suspended`, `Active` → `Archived`, `Suspended` → `Active` and `Suspended` → `Archived`. Every transition not in this list is prohibited.

### 4.3 General transition invariants

**TEN-LIFE-001** — Every transition MUST validate TenantId, current state, applicable business/legal/security conditions, actor identity and required permission on the server.

**TEN-LIFE-002** — A transition MUST be atomic. Concurrent requests MUST NOT both succeed against the same obsolete source state.

**TEN-LIFE-003** — A transition MUST create one immutable historical event with permanent event identity, TenantId, previous and new state, UTC timestamp, monotonic sequence/version, actor or process, reason/foundation and related request/evidence references.

**TEN-LIFE-004** — Administrative transitions require the applicable request, review and authorization evidence. Approved automatic transitions identify the process, incident and supporting evidence.

**TEN-LIFE-005** — Administrative situations, investigations, requests, approvals, notifications, contract changes or network failures do not themselves change the Tenant lifecycle state.

**TEN-LIFE-006** — A pre-execution condition failure prevents the transition. Where applicable, the associated request is closed as `NotExecutable` with the reason and originating operation recorded.

**TEN-LIFE-007** — Once the state change is committed, a later failure in a dependent effect does not automatically reverse it. The incomplete effect is reconciled idempotently.

**TEN-LIFE-008** — Corrections never overwrite or delete the original event. They create a new traceable record.

**TEN-LIFE-009** — Inactivity, lack of recent usage or absence of product contracts does not automatically change the general Tenant lifecycle state.

## 5. Administrative requests, authority and separation of duties

### 5.1 Request lifecycle

Lifecycle procedures use the following request states where applicable:

- `PendingInformation`
- `PendingReview`
- `PendingAuthorization`
- `Authorized`
- `Rejected`
- `Withdrawn`
- `NotExecutable`
- `Executed`

`Authorized` means authorization has been granted but execution has not yet occurred. `Rejected`, `Withdrawn`, `NotExecutable` and `Executed` are terminal request outcomes.

**TEN-AUTH-001** — An incomplete request remains `PendingInformation`; it cannot advance to authorization.

**TEN-AUTH-002** — At most one open request of the same operation type may exist for a Tenant at a time. Creation and state changes are concurrency-safe.

**TEN-AUTH-003** — A terminal request does not change Tenant state by itself. A new request may be created when the Tenant state and procedure permit it; the new request references relevant prior requests.

**TEN-AUTH-004** — Request, review and authorization are distinct responsibilities and permissions. The applicable permissions are operation-specific, server-enforced and assigned only to verified administrative identities.

**TEN-AUTH-005** — A requester MUST NOT authorize their own request. The requester and authorizer are distinct actors.

**TEN-AUTH-006** — Delegation must be explicit, scoped, time-bounded where applicable and revocable. Sub-delegation is prohibited unless expressly permitted. Conflicts of interest require abstention.

**TEN-AUTH-007** — Revoking an administrator's permission does not automatically invalidate decisions validly completed before revocation.

**TEN-AUTH-008** — An administrator may act only within the assigned permission, verified identity and recorded authority. Every decision records actor, UTC time, reason, evidence and result.

### 5.2 Administrative situations

Administrative situations are independent of lifecycle state. The approved situation types are:

- `IdentityDuplicateReview`
- `IdentityVerificationPending`
- `LegalHold`
- `AdministrativeInvestigation`
- `PreventiveRestriction`
- `LegalRepresentationPending`
- `CorporateSuccessionReview`
- `LegalEntityDissolutionReview`

A situation may restrict specified operations or permissions when its approved rules require it. It does not automatically change the Tenant state. Its scope, evidence, owner, start/end and resolution are recorded. On-Premises installations do not use these central SaaS administrative situations.

## 6. Activation procedure

### 6.1 Request

**TEN-ACT-001** — Only a SaaS Tenant in `PendingActivation` may request activation. The request identifies the Tenant by TenantId.

**TEN-ACT-002** — The activation dossier contains the business identity evidence, legal/tax information applicable to jurisdiction and legal form, legal representative or authorized person's evidence of authority, and an administrative contact.

**TEN-ACT-003** — The KUKULCAN requester must have `Tenants.Activation.Request` and a verified administrative identity.

**TEN-ACT-004** — Submission starts a procedure; it does not activate the Tenant. Missing mandatory information leaves the request in `PendingInformation`.

**TEN-ACT-005** — Each supplied item records provenance, contributor/responsible actor and UTC date/time.

### 6.2 Review

**TEN-ACT-006** — A complete request advances to `PendingReview`. Review is performed by a verified KUKULCAN administrator with `Tenants.Activation.Review`.

**TEN-ACT-007** — Review checks legal identity, legal/tax consistency, existence/registration, representation and current authority, possible duplicates, administrative/legal blockers, completeness, validity and evidence sufficiency.

**TEN-ACT-008** — Missing or unclear information returns the request to `PendingInformation`; satisfactory review advances it to `PendingAuthorization`.

**TEN-ACT-009** — The reviewer records identity, UTC time, checks, evidence and result. Review is not authorization or execution.

### 6.3 Authorization

**TEN-ACT-010** — Authorization requires a verified KUKULCAN administrator with `Tenants.Activation.Authorize`, distinct from the original requester.

**TEN-ACT-011** — The authorizer rechecks the review and evidence, Tenant state, pending archival, blockers, incompatible situations and current representation authority.

**TEN-ACT-012** — Authorization is explicit, reasoned, recorded and bound to the exact Tenant and request. It cannot be reused or executed more than once.

**TEN-ACT-013** — Approval sets the request to `Authorized` but does not yet change Tenant state. Rejection sets `Rejected`; missing information returns to `PendingInformation`; an insurmountable impediment sets `NotExecutable`.

### 6.4 Execution

**TEN-ACT-014** — Only an `Authorized` request may execute, and execution is performed by the central Tenants service.

**TEN-ACT-015** — Immediately before execution, revalidate `PendingActivation`, authorization validity, no pending archival, no blocker and no incompatible situation.

**TEN-ACT-016** — The transition `PendingActivation` → `Active` is atomic and references the request, review and authorization. Its effective timestamp is server-generated UTC.

**TEN-ACT-017** — Failure before commit leaves the Tenant in `PendingActivation`. Failure after commit does not roll back activation; dependent effects are reconciled.

**TEN-ACT-018** — Execution is idempotent and sets the request to `Executed`. Activation does not create contracts, product permissions, users or business relationships.

### 6.5 Rejection, withdrawal and repeat requests

**TEN-ACT-019** — Rejection is explicit, reasoned and performed by an authorized KUKULCAN authorizer other than the requester.

**TEN-ACT-020** — A complete request awaiting authorization may be withdrawn by a KUKULCAN administrator with `Tenants.Activation.Request`; the administrator need not be the original requester. A `PendingInformation` request is not withdrawn under this rule.

**TEN-ACT-021** — Rejection, withdrawal, `NotExecutable` and execution do not themselves change Tenant state. A new request may be submitted if the Tenant remains `PendingActivation`; it has a new identity and references prior attempts.

**TEN-ACT-022** — No automatic time-based expiry applies unless an explicit legal obligation or approved administrative rule requires it.

### 6.6 Notifications

**TEN-ACT-023** — Submitting an activation request notifies the KUKULCAN administrative team. Relevant responsible parties are notified when the request changes state.

**TEN-ACT-024** — The requester receives notifications for requests for additional information, satisfactory review, authorization, rejection, withdrawal, `NotExecutable` and execution.

**TEN-ACT-025** — Notifications use registered and verified administrative contacts. Their content identifies the Tenant and request, explains any required action and minimizes sensitive information.

**TEN-ACT-026** — A legal restriction or active investigation may limit notification when the restriction and its basis are recorded.

**TEN-ACT-027** — Each notification records recipient, channel, UTC time, content/reference and delivery result. Delivery failure does not reverse or invalidate the underlying operation. Retries and tracking must not duplicate decisions or transitions.

### 6.7 Activation and product contracting

**TEN-ACT-028** — Activation and product contracting are independent. A Tenant may be `Active` without any product contract.

**TEN-ACT-029** — Activation does not create Tenant–Product contracts. New contracts may be initiated only for an `Active` Tenant and follow their own contractual authorization process.

**TEN-ACT-030** — Product tenant selectors depend on a valid Tenant–Product contract/assignment. Being `Active` does not itself guarantee product availability.

**TEN-ACT-031** — Contract cancellation or expiry does not change the general Tenant lifecycle state.

## 7. Suspension procedure

### 7.1 Ordinary suspension

**TEN-SUS-001** — Ordinary suspension is permitted only from `Active` and requires a reasoned, documented KUKULCAN request, review and prior human authorization.

**TEN-SUS-002** — The requester and authorizer must be different actors. The authorizer must have the operation-specific authorization permission.

**TEN-SUS-003** — The approved principal cause catalogue is `CONTRACT_BREACH`, `NON_PAYMENT`, `FRAUD`, `SECURITY_RISK`, `LEGAL_REQUIREMENT`, `REGULATORY_BREACH` and `OTHER`. `OTHER` requires an explanatory description.

**TEN-SUS-004** — The authorization identifies the Tenant, cause, request, evidence and effective decision. Execution revalidates the source state and blockers, then atomically changes `Active` to `Suspended`.

### 7.2 Automatic critical-isolation suspension

**TEN-SUS-005** — Automatic suspension is permitted only for a critical incident involving isolation between Tenants, where evidence identifies the originating Tenant unambiguously. An isolated authorization failure or ordinary access denial is not sufficient.

**TEN-SUS-006** — An unattributed systemic incident, or an incident whose originating Tenant cannot be identified reliably, MUST NOT automatically suspend a Tenant.

**TEN-SUS-007** — The automatic action records the incident, evidence, process identity, Tenant, UTC time and transition. Investigation and remediation continue through their own procedures.

### 7.3 Suspension effects

**TEN-SUS-008** — Suspension administratively cancels active Tenant–Product contracts according to the approved contract rules. It does not erase the contracts or their history.

**TEN-SUS-009** — Incompatible ordinary pending requests are resolved or closed as `NotExecutable`; a pending archival request remains for its independent review.

**TEN-SUS-010** — Suspension does not delete Tenant identity, users, historical relationships, obligations or evidence.

## 8. Reactivation procedure

**TEN-REA-001** — Reactivation is permitted only from `Suspended`. A request identifies the Tenant and the specific suspension being addressed.

**TEN-REA-002** — A request may be submitted by the Tenant through an accredited legal representative or by an authorized KUKULCAN administrator.

**TEN-REA-003** — Reactivation requires KUKULCAN review and explicit authorization. The requester cannot authorize their own request.

**TEN-REA-004** — The original suspension cause must be resolved and evidenced. There must be no pending critical incident, legal/administrative blocker or outstanding isolation/security verification.

**TEN-REA-005** — If suspension resulted from an automatic critical-isolation incident, the investigation must be complete, technical remediation evidenced and isolation/security controls verified before authorization.

**TEN-REA-006** — Execution revalidates all conditions and atomically changes `Suspended` to `Active`. A new incident or blocker before execution prevents the transition and may close the request as `NotExecutable`.

**TEN-REA-007** — Reactivation does not automatically restore contracts, access grace periods or prior product entitlements. Each Tenant–Product contract is evaluated and restored or newly contracted only under its own rules.

## 9. Archival procedure

### 9.1 Request, review and authorization

**TEN-ARC-001** — Archival may be requested from `PendingActivation`, `Active` or `Suspended`. It is not available from `Archived`.

**TEN-ARC-002** — The request may be made by the Tenant through an accredited legal representative or an authorized KUKULCAN administrator. It must identify the Tenant, reason and supporting authority.

**TEN-ARC-003** — Archival requires KUKULCAN review and express authorization by an actor distinct from the requester.

**TEN-ARC-004** — Review covers contracts, obligations, open procedures, legal circumstances, in-flight operations, investigations and suspension incidents. Conflicting activation, reactivation or suspension requests must be explicitly resolved.

**TEN-ARC-005** — Outstanding financial obligations do not by themselves prevent archival unless an express legal or administrative prohibition applies. Obligations remain recorded and enforceable under their own rules.

**TEN-ARC-006** — A Tenant suspended after an automatic critical-isolation incident may be archived without first being reactivated. The related investigation and incident files must be reviewed and any express legal/administrative impediment resolved.

### 9.2 Execution and effects

**TEN-ARC-007** — Immediately before execution, revalidate the source state, authorization, blockers, legal holds and incompatible operations. The state transition is atomic.

**TEN-ARC-008** — Archival from `PendingActivation`, `Active` or `Suspended` changes the Tenant to `Archived`, records references to related requests/reviews/authorizations and suspension/incident files, and is irreversible.

**TEN-ARC-009** — Archival irrevocably cancels active and future Tenant–Product contracts and prevents new contracts. Contract and obligation histories remain.

**TEN-ARC-010** — Incompatible pending reactivation/suspension requests are expressly resolved or closed with history preserved.

**TEN-ARC-011** — Archival does not delete TenantId, legal identity history, users, historical relationships, obligations, audit records or legally retained evidence.

## 10. Identity dossier and verification requirements

### 10.1 Minimum identity dossier

The SaaS identity dossier includes, as applicable:

1. Country and principal legal jurisdiction.
2. Legal form or legal category.
3. Official legal name.
4. Official tax identifier where required.
5. Registration identifier where applicable.
6. Registered/legal address.
7. Legal representative or person authorized to act.
8. Administrative contact.
9. Incorporation or legal-existence commencement date where applicable.
10. Documentation sufficient for the jurisdiction and legal form.

For entities without separate legal personality, the dossier identifies the natural person or legal entity that lawfully carries on the activity and assumes the obligations. Legally inapplicable fields are not artificially required.

The ten minimum dossier elements are independently verifiable requirements:

**TEN-DOS-041** — Record the country of constitution and principal legal jurisdiction, distinguishing them when they are not the same.

**TEN-DOS-042** — Record the legal form or legally recognized category under the applicable jurisdiction.

**TEN-DOS-043** — Record the official legal name exactly as established by the competent authority, preserving original language and characters.

**TEN-DOS-044** — Record the official tax identifier when the applicable jurisdiction requires one, together with its issuing jurisdiction.

**TEN-DOS-045** — Record the official registration identifier when registration is applicable, together with the issuing registry.

**TEN-DOS-046** — Record the registered or legally recognized address and its jurisdictional meaning.

**TEN-DOS-047** — Identify the legal representative or person authorized to act and retain evidence of the authority and its scope.

**TEN-DOS-048** — Record a designated administrative contact and the contact details necessary for the approved administrative purpose.

**TEN-DOS-049** — Record the incorporation date or commencement of legal existence when that concept exists and is applicable to the entity.

**TEN-DOS-050** — Retain documentation sufficient to establish the entity's identity, legal existence and capacity under the applicable jurisdiction and legal form.

**TEN-DOS-051** — Where the business is carried on by a natural person, record the civil and tax identification data required by the applicable law for that person. Keep those legal identity attributes distinct from any trade name, brand or commercial designation.

**TEN-DOS-052** — For a natural-person business owner or sole proprietor, record the person's official civil name exactly as shown in the authoritative identity evidence, preserving original spelling and script where applicable.

**TEN-DOS-053** — Record the official personal identity document or identifier required by the jurisdiction, including identifier type, issuing country/authority and validity or expiry information when applicable. Verify it using legally acceptable evidence and restrict access to the minimum necessary data.

**TEN-DOS-054** — Record the personal tax identifier required for the business activity, its issuing jurisdiction and its legal role. Distinguish a personal tax identifier from a separate business, trade or registry identifier; do not assume they are interchangeable.

**TEN-DOS-055** — Record the civil domicile, tax domicile or business address only to the extent required by applicable law. Identify the legal meaning of each address and do not conflate a person's domicile, a registered office, operating premises or an administrative contact address.

**TEN-DOS-056** — Where age, legal capacity, guardianship or representation affects the person's ability to carry on the activity or assume obligations, verify only the legally relevant facts and retain evidence of the guardian or representative's identity, authority, scope and validity.

**TEN-DOS-057** — Record any trade name, commercial designation or brand separately from the natural person's civil identity and link it to that person as the business operator. A trade name does not create a separate legal person or replace the proprietor's legal identity.

**TEN-DOS-058** — Where the activity is regulated, record the licenses, professional qualifications, permits or sector registrations legally required for that natural person and activity, including issuing authority and validity where applicable.

**TEN-DOS-059** — Retain evidence that the natural person is entitled to carry on the declared activity and is the person who assumes its legal obligations, using the registration, tax, licensing or equivalent evidence applicable in that jurisdiction.

**TEN-DOS-060** — Do not require or retain date of birth, nationality, family details, personal domicile or other personal attributes unless a specific applicable legal or regulatory requirement makes the field necessary. Record a mandatory field as not applicable only with a documented jurisdictional reason.

### 10.2 Jurisdiction- and form-specific requirements

**TEN-DOS-001** — Additional requirements depend on country, jurisdiction, legal form and nature of the entity.

**TEN-DOS-002** — Conditional requirements may include additional tax identifiers, commercial-register entries, licenses, authorizations or sector registrations.

**TEN-DOS-003** — Foreign entities must evidence existence under their law of origin and, where applicable, authority to operate in the jurisdiction of activity. Applicable translation, legalization, apostille and equivalence requirements must be met.

**TEN-DOS-004** — A field that does not legally exist for the entity is recorded as not applicable with a reason. Requirements are defined through documented jurisdiction/legal-form rules, not undocumented discretion.

**TEN-DOS-005** — Legal or regulatory changes update the applicable rules without retroactively invalidating earlier decisions made under the rules then in force.

### 10.3 Documentary evidence — Approved Decision 110

**TEN-DOS-006** — Each mandatory legal/tax datum must be supported by an official document or a verifiable authoritative registry source.

**TEN-DOS-007** — Evidence must allow the entity's identity and legal existence to be checked. Constitution, registration and tax certificates are required where applicable.

**TEN-DOS-008** — Representation is evidenced through current documents establishing the person's authority and scope of action.

**TEN-DOS-009** — Where available, evidence records issuing authority, reference number, issue date and validity period.

**TEN-DOS-010** — A reliable direct official-source verification may be used as evidence when its source, reference, access date and result are retained.

**TEN-DOS-011** — A self-declaration does not replace official evidence where that evidence is legally required.

**TEN-DOS-012** — Insufficient, illegible, contradictory or unverifiable evidence leaves the request in `PendingInformation`.

### 10.4 Pending information — Approved Decision 111

**TEN-DOS-013** — Each missing or unresolved requirement is individually identified and classified as missing information, missing document, incomplete/illegible document, pending external verification or discrepancy requiring clarification.

**TEN-DOS-014** — A request cannot advance to `PendingAuthorization` while a mandatory requirement remains unresolved.

**TEN-DOS-015** — The Tenant or an authorized administrator may provide missing information. Every submission records author, UTC date/time, content and requirement reference.

**TEN-DOS-016** — New submissions are reviewed again. An unavailable external source is not automatically evidence of non-compliance or falsity.

**TEN-DOS-017** — A legally inapplicable requirement is closed as not applicable with a documented justification.

**TEN-DOS-018** — Pending information does not itself change the Tenant lifecycle state.

### 10.5 Activation-blocking requirements — Approved Decision 112

A Tenant in `PendingActivation` MUST NOT transition to `Active` while an applicable activation blocker remains unresolved.

**TEN-DOS-061** — Activation is prohibited when the Tenant's legal existence or legal identity has not been sufficiently evidenced.

**TEN-DOS-062** — Activation is prohibited when a mandatory tax or registry identifier, or an alternative legally valid in the applicable jurisdiction, is missing.

**TEN-DOS-063** — Activation is prohibited until the identity and required authority/scope of the legal representative or other person empowered to act have been verified.

**TEN-DOS-064** — Activation is prohibited while a material discrepancy affecting legal identity remains unresolved.

**TEN-DOS-065** — Activation is prohibited while a suspected duplicate that may affect the Tenant's legal identity remains unresolved.

**TEN-DOS-066** — An open archival request blocks activation only when its applicable rules expressly establish that blocking effect.

**TEN-DOS-067** — An express legal or administrative prohibition, or an open administrative situation that expressly prevents activation, blocks activation for its documented scope and effective period.

**TEN-DOS-068** — Activation is prohibited when available evidence is insufficient to establish a mandatory legal requirement. A pending external verification of an essential requirement also blocks activation until a satisfactory result is obtained.

**TEN-DOS-069** — The absence of a commercial contract, product subscription or non-mandatory commercial information MUST NOT be treated as an activation blocker.

**TEN-DOS-070** — Every activation blocker MUST be individually identified, justified, linked to the corresponding activation dossier requirement and supporting case/evidence, and retained with its resolution. A blocker cannot be applied through an undocumented or discretionary criterion.

### 10.6 Data classification for activation — Approved Decision 112

Activation data is classified into the following categories:

| Classification | Required data / examples | Activation effect |
|---|---|---|
| Essential | Sufficiently evidenced legal identity; country and principal legal jurisdiction; legal form/category; official legal name; mandatory tax identifier or legally valid alternative; evidence of legal existence/capacity; verified legal representation or authority; valid administrative contact; and mandatory documents under applicable law. | Every applicable essential item must be supplied and satisfactorily verified before authorization. |
| Conditionally essential | Additional registry identifiers; sector licenses or authorizations; special tax registrations; foreign-entity documents; and evidence specific to a legal form. | Required only when legally applicable to the entity or declared activity. An applicable missing or unverified item blocks authorization. |
| Complementary | Trade names and brands; additional telephone numbers and contacts; secondary operating addresses; commercial information not needed to establish identity; and other informational data. | Absence does not block activation. |

**TEN-DOS-071** — The absence of an essential item prevents activation authorization.

**TEN-DOS-072** — The absence of a conditionally essential item prevents activation authorization only when that item is legally applicable to the entity or declared activity.

**TEN-DOS-073** — The absence of complementary data MUST NOT prevent activation.

**TEN-DOS-074** — A requirement that is legally inapplicable to the entity or activity is recorded as not applicable with a documented jurisdictional/legal-form justification; it is not treated as missing information.

**TEN-DOS-075** — An external verification pending for an essential item prevents activation until the result is satisfactory. Source unavailability alone is not a finding of falsity or non-compliance.

**TEN-DOS-076** — The classification rules MUST be documented for each applicable jurisdiction and legal form. They MUST be objective, reproducible and non-discretionary.

**TEN-DOS-077** — Classification and verification MUST NOT be used to collect personal or business data that is unnecessary for legal identity, legal capacity, representation or another expressly applicable legal requirement. Data collection remains purpose-limited and minimized.

These classifications complement the jurisdiction-specific requirements in TEN-DOS-001–005, the documentary evidence rules in TEN-DOS-006–012 and the pending-information rules in TEN-DOS-013–018.

### 10.7 Updating identity data — Approved Decision 113

**TEN-DOS-019** — Legal and identity data must be kept current throughout the SaaS Tenant lifecycle.

**TEN-DOS-020** — Every change creates a new version; the previous value is not overwritten. Record previous/new value, responsible actor, UTC date/time and supporting evidence.

**TEN-DOS-021** — Legal name, address, tax/registration identifiers and representation changes are verified under the applicable jurisdiction rules. A new representative's authority must be evidenced and the previous representative's validity period closed.

**TEN-DOS-022** — Transformations, mergers, divisions and successions follow the specific continuity rules and do not automatically change TenantId.

**TEN-DOS-023** — Material identity changes may open an administrative review. A relevant unresolved discrepancy may block affected operations but does not automatically change general Tenant state.

**TEN-DOS-024** — Changes to complementary data do not require legal review unless they reveal a material discrepancy.

**TEN-DOS-078** — Versioned identity data and its effective periods, responsible actors, UTC timestamps and supporting evidence MUST permit reconstruction of the complete legal identity applicable to the Tenant at any specified historical instant.

### 10.8 Periodic verification and legal capacity — Approved Decision 114

**TEN-DOS-025** — Identity is verified periodically according to jurisdiction, legal form, entity nature and risk, and extraordinarily after material changes, registry alerts, discrepancies or identity-related incidents.

**TEN-DOS-026** — Each verification records UTC date/time, actor/process, sources, evidence and result: satisfactory, discrepancy, pending information, source unavailable or apparently extinguished.

**TEN-DOS-027** — Source unavailability does not prove extinction or automatically invalidate identity. Apparent extinction requires express legal review and resolution.

**TEN-DOS-028** — Dissolution, liquidation, insolvency, extinction, loss of license or capacity is assessed distinctly; these conditions do not have interchangeable legal effects.

**TEN-DOS-029** — Where a person or entity loses authority to act, the legally entitled representative must be identified. If none is verified, record `LegalRepresentationPending`.

**TEN-DOS-030** — Operations requiring valid legal capacity or representation may be blocked while the matter is unresolved. Existing financial, contractual and legal obligations remain preserved.

**TEN-DOS-031** — A legally evidenced extinction may justify proposing archival but does not replace the archival authorization and execution procedure.

### 10.9 Loss or modification of legal capacity — Approved Decision 115

**TEN-DOS-079** — Loss, extinction or modification of an entity’s legal capacity MUST be handled through a specific administrative case. The case records its scope, trigger, responsible owner, evidence, status and resolution.

**TEN-DOS-080** — Detection of possible dissolution, liquidation, extinction, insolvency or loss of authorization MUST NOT automatically change the Tenant lifecycle state. The applicable state transition rules remain separate.

**TEN-DOS-081** — The legal situation MUST be verified using relevant official sources and legally valid documentation. The source, query/issue date, evidence, result and verification responsibility are recorded.

**TEN-DOS-082** — Dissolution, liquidation in progress, registry extinction and legal succession MUST be assessed as distinct legal situations; no one situation is presumed to have the same effects as another.

**TEN-DOS-083** — Where legal succession exists, the previously approved legal-identity continuity procedure applies. Continuity MUST be supported by legally valid evidence and an explicit resolution; TenantId and related records are not transferred automatically.

**TEN-DOS-084** — If the entity has lost or its capacity to act is restricted, the case MUST identify the person legally entitled to represent it during the procedure, including the scope and validity of that authority.

**TEN-DOS-085** — If no legally valid representative is evidenced, the administrative situation `LegalRepresentationPending` MUST be recorded and maintained until resolved.

**TEN-DOS-086** — Operations requiring legal capacity or valid representation MAY be blocked while the case remains unresolved. Restrictions MUST be limited to affected operations and recorded with their basis and scope.

**TEN-DOS-087** — Existing contractual, financial and legal obligations MUST be preserved and handled under their respective rules. A capacity case does not extinguish, transfer or settle those obligations by itself.

**TEN-DOS-088** — Every resolution MUST record its legal basis, evidence, responsible actors, UTC timestamps, outcome and effects on the company’s legal identity and historical record.

**TEN-DOS-089** — Legally evidenced extinction MAY justify a proposal to archive the Tenant, but MUST NOT bypass the independent archival request, review, authorization and execution procedure.

### 10.10 Identity-data quality and coherence — Approved Decision 116

**TEN-DOS-090** — Identity data MUST be validated syntactically and semantically under the rules applicable to the relevant jurisdiction and legal form.

**TEN-DOS-091** — Tax and registry identifiers MUST be normalized for comparison and processing without losing the original value or official representation. Both original and normalized forms retain provenance.

**TEN-DOS-092** — Legal names MUST preserve their official form, including original characters, language and denomination where applicable. A transliteration or normalized search form MUST NOT replace the official value.

**TEN-DOS-093** — Addresses MUST be structured according to the relevant country’s conventions. A universal postal format MUST NOT be imposed where it would distort the official address.

**TEN-DOS-094** — Dates MUST preserve their legal meaning and be stored with unambiguous temporal references, distinguishing date-only legal facts from instants where applicable.

**TEN-DOS-095** — Related identity data MUST be checked for coherence: jurisdiction, country, legal form, identifiers, registry records and documentary evidence must refer to the same legal entity or have an explicitly documented explanation.

**TEN-DOS-096** — Automated validation MAY identify errors, inconsistencies and discrepancies, but MUST NOT replace legal verification where the nature or consequence of the issue requires it.

**TEN-DOS-097** — A correction MUST preserve the prior value, its provenance, validity/effective period and the actor and UTC time responsible for the correction. Original data is not overwritten or erased by correction.

**TEN-DOS-098** — Invalid, incomplete or contradictory identity data MUST be marked for correction or review. Such a finding MUST NOT automatically change the general Tenant lifecycle state; any operational restriction follows the specific applicable rule and scope.

**TEN-DOS-099** — Validation rules MUST be versioned and retained so that a historical validation result can be reproduced using the exact rules applicable at that time.

### 10.11 Access, confidentiality and identity-dossier handling — Approved Decision 117

**TEN-DOS-032** — Validate data syntactically and semantically under jurisdiction-specific rules. Preserve original official identifiers alongside normalized values.

**TEN-DOS-033** — Preserve official legal names, original language and characters; structure addresses according to the country; store dates unambiguously and preserve their legal meaning.

**TEN-DOS-034** — Cross-check consistency among jurisdiction, legal form, identifiers, registry records and evidence. Automated checks do not replace legal verification where needed.

**TEN-DOS-035** — Validation and classification rules are versioned so historical results can be reproduced. Corrections create new records and do not erase original data.

**TEN-DOS-036** — Identity dossiers are accessible only to authorized users/processes for an approved purpose. Access is limited to the information required by each responsibility.

**TEN-DOS-037** — Sensitive documents are not exposed through ordinary catalogue queries. Consumers receive only identity fields required for their authorized operations.

**TEN-DOS-038** — Consultation, download, modification and transmission of sensitive evidence are audited with actor, purpose and UTC time. Third-party transmission requires a legal basis and appropriate controls.

**TEN-DOS-039** — Data is not used for incompatible purposes. Personal data is minimized and handled under applicable access, rectification, erasure, restriction and other rights.

**TEN-DOS-040** — Unauthorized access or confidentiality incidents create an independent security case; they do not automatically change Tenant state.

## 11. Historical integrity, availability and operational consistency

### 11.1 Historical record

**TEN-HIS-001** — Every lifecycle transition creates a permanent, uniquely identified historical event with TenantId, previous/new state, UTC timestamp, monotonic sequence/version, actor/process, reason and related request/authorization/evidence.

**TEN-HIS-002** — Historical records include related contract effects, administrative situations, incidents and dependent operations where relevant.

**TEN-HIS-003** — The history must reconstruct the Tenant's state and legal identity at any point in time, subject to lawful access and retention restrictions.

**TEN-HIS-004** — A correction or later resolution adds a new event; it does not rewrite the original decision or event.

### 11.2 Communication failure and recovery

**TEN-HIS-005** — The central catalogue remains the sole SaaS authority. A consumer cannot create a substitute identity or treat stale cache as authoritative authorization.

**TEN-HIS-006** — Operations requiring central resolution/validation fail safely when the service is unavailable. Unrelated operations may continue only if isolation, security and consistency remain intact.

**TEN-HIS-007** — A communication failure does not itself suspend, archive, activate or otherwise change Tenant state.

**TEN-HIS-008** — After recovery, dependent operations revalidate against central state. Incomplete dependent effects are reconciled without inventing a lifecycle transition.

### 11.3 In-flight operations and concurrency

**TEN-HIS-009** — A long-running operation revalidates relevant Tenant state, authorization and blockers immediately before committing persistent effects.

**TEN-HIS-010** — State transition and its required core history are atomic. Concurrent operations use state/version checks so stale source-state commands cannot succeed.

**TEN-HIS-011** — A committed state transition is not rolled back automatically because a later notification, contract effect or external integration failed. The dependent effect remains explicitly pending reconciliation.

**TEN-HIS-012** — Reconciliation is idempotent and records partial results, failures, retries and final outcome.

### 11.4 Idempotency and temporal ordering

**TEN-HIS-013** — Repeated delivery of the same operation identifier must not create duplicate transitions or duplicate effects.

**TEN-HIS-014** — Each Tenant's historical events have a monotonic sequence/version. UTC timestamps are retained as time metadata; sequence/version establishes authoritative order when timestamps coincide or delivery is delayed.

**TEN-HIS-015** — Consumers use event version and causal references to identify current state and reconcile events received out of order. They must not infer or invent missing transitions.

**TEN-HIS-016** — Historical reconstruction distinguishes effective business dates from event timestamps and preserves the temporal semantics approved for each operation.

## 12. Retention, Legal Hold and disposition — Approved Decision 118

### 12.1 Retention categories and governing rules

The retention model distinguishes:

1. Permanent TenantId.
2. Legal identity history: names, legal forms, tax/registration identifiers and legal addresses with validity periods.
3. Representation: representatives, powers, evidence and validity periods.
4. Administrative cases: requests, reviews, authorizations, resolutions and investigations.
5. Documentary evidence: official documents, certificates, source records and verification evidence.
6. Contact and personal data.
7. Audit and security records.
8. Derived data: validation, classification and verification results.

Each category has its own legal, contractual, tax, administrative and security retention basis. No arbitrary universal retention period is introduced. Contract termination or `Archived` status does not by itself authorize deletion.

### 12.2 Permanent and historical identity

**TEN-RET-001** — TenantId is permanent and cannot be deleted, reused or reassigned.

**TEN-RET-002** — Legal identity history is retained to reconstruct legal-name, legal-form, identifier and address changes and their validity periods.

**TEN-RET-003** — Former tax and registry identifiers remain linked to their issuing jurisdictions and validity periods. Historical addresses are not presented as current addresses.

**TEN-RET-004** — Transformations, mergers, divisions and successions retain evidence and historical relationships. Extinction does not erase identity history, obligations or case references.

**TEN-RET-005** — Personal data embedded in historical identity is reviewed for necessity and lawful retention. Where erasure is required, use lawful anonymization or equivalent measures while preserving valid referential integrity.

### 12.3 Administrative cases and evidence

**TEN-RET-006** — Activation, suspension, reactivation, archival, investigation and identity-review files are retained according to their legal nature and basis.

**TEN-RET-007** — Requests, reviews, authorizations, resolutions, executions, rejections, withdrawals and non-executable outcomes remain independent historical records.

**TEN-RET-008** — Closed or terminal cases are not deleted merely because they are closed. Related cases are cross-referenced without unnecessary document duplication.

**TEN-RET-009** — Decisions must be reproducible using the rules and evidence available when adopted. Litigation, investigation or legal requirements block disposition of affected records.

**TEN-RET-010** — Documentary evidence retains identity, provenance, issuer, issue/receipt dates and the requirement it supports. Superseded or expired documents remain historical evidence where necessary, but are not represented as currently valid.

**TEN-RET-011** — External registry evidence retains source reference, query date/time, result and a verifiable copy/representation where lawful. Translations, apostilles, legalizations and equivalence records remain linked to the original.

### 12.4 Personal data and contacts

**TEN-RET-012** — Personal data is retained only while necessary for its lawful purpose. Ending a representative's or contact's role closes its validity period but does not automatically erase required history.

**TEN-RET-013** — A person's data is not retained merely because the Tenant continues to exist. Rights requests are handled through specific procedures.

**TEN-RET-014** — Where erasure or anonymization is legally required, it must propagate to copies, replicas, exports, derived data and backups according to controlled technical cycles and legal requirements.

**TEN-RET-015** — A disposition record must not unnecessarily reproduce the personal data that was erased.

### 12.5 Audit, security and derived data

**TEN-RET-016** — Audit records retain actor/process, operation, affected resource, result and UTC time for the applicable lawful/security period. They enable reconstruction of relevant access and administrative actions.

**TEN-RET-017** — Audit and security records are protected from unauthorized alteration, access and loss. They must not contain passwords, secrets, credentials or unnecessary personal data.

**TEN-RET-018** — Changes or deletion of audit records are restricted and themselves traceable. Incident, investigation or litigation may justify a scoped retention block.

**TEN-RET-019** — Verification results retain their source, originating record, rule/version, result and UTC date. Historical results are not overwritten by later results.

**TEN-RET-020** — Derived data inherits applicable purpose, access and retention restrictions from personal data sources. Rectification of source data triggers an assessment of affected derived results.

**TEN-RET-021** — Validation rules and classification policies remain available as long as needed to reproduce historical decisions. Obsolete results are marked historical, not current.

### 12.6 Legal Hold

**TEN-RET-022** — A Legal Hold may protect any information category, document, case or record where required by law, litigation, investigation or competent authority request.

**TEN-RET-023** — Each hold records basis, scope, responsible actor, start date and related authority/case. It identifies exactly which data and periods are protected.

**TEN-RET-024** — While active, a hold blocks deletion, anonymization or alteration of in-scope records unless expressly authorized by law.

**TEN-RET-025** — Automated disposition must check every applicable hold. A hold does not protect unrelated data.

**TEN-RET-026** — Scope changes and release require a documented decision by an authorized responsible person. Concurrent holds are independent; releasing one does not release records covered by another.

**TEN-RET-027** — When released, affected records return to ordinary retention rules; release does not automatically delete them.

### 12.7 Disposition execution

**TEN-RET-028** — Disposition is a controlled, authorized and auditable process. Before execution, check category, retention period, legal obligations, holds and required references.

**TEN-RET-029** — Permitted methods include definitive deletion, irreversible anonymization, secure document destruction or transfer to a restricted historical archive, as legally appropriate.

**TEN-RET-030** — Disposition must verify that no functional/legal reference or obligation requires the data to remain identifiable.

**TEN-RET-031** — Backups, replicas, exports and secondary systems are in scope. Where immediate backup deletion is technically infeasible, the copy is isolated, protected and subject to a documented expiry cycle.

**TEN-RET-032** — Partial or failed disposition remains incomplete and must be reconciled. The process is idempotent and must not report success until all required operations are verified.

**TEN-RET-033** — Minimum evidence of disposition is retained without reproducing the erased information. TenantId and records subject to mandatory retention are not removed.

### 12.8 Policy review and case closure

**TEN-RET-034** — Retention policies are periodically reviewed against legal, regulatory, contractual and technology changes across relevant SaaS jurisdictions.

**TEN-RET-035** — Each policy identifies version, jurisdiction, affected categories, legal basis, effective period, reviewer, sources and approval.

**TEN-RET-036** — Policy changes do not retroactively invalidate lawful prior dispositions. Newly unnecessary data enters the applicable disposition process; new obligations apply to their documented scope.

**TEN-RET-037** — Superseded policy versions remain available to reconstruct the rules in force at a historical date.

**TEN-RET-038** — Each retention/disposition case identifies affected categories, basis, policy version, evaluated periods, hold checks, chosen method, actor, UTC time, scope and outcome.

**TEN-RET-039** — Partial failures remain open until reconciled. Exceptions require justification and approval by an authorized responsible person.

**TEN-RET-040** — Closure requires evidence that all planned operations completed. A closed case remains subject to its own retention policy and does not extinguish continuing obligations.

## 13. Transition and procedure summary

| Procedure | Source state | Resulting state | Essential control |
|---|---|---|---|
| Activation | PendingActivation | Active | Verified identity dossier, review, separate authorization and atomic execution. |
| Ordinary suspension | Active | Suspended | Human KUKULCAN authorization, documented cause and evidence. |
| Critical isolation suspension | Active | Suspended | Automatic action only when the originating Tenant is unambiguously identified. |
| Reactivation | Suspended | Active | Original cause resolved, investigation/security checks complete and KUKULCAN authorization. |
| Archival | PendingActivation, Active or Suspended | Archived | KUKULCAN authorization, blocker review, contract cancellation and irreversible execution. |

Requests and administrative situations are not Tenant lifecycle states. They do not independently perform a transition.

## 14. Decision traceability

This specification consolidates the approved decision set through Decision 129. The following index identifies the decision ranges and their consolidated requirement sections.

| Approved decisions | Consolidated subject | Requirement IDs | Requirement sections |
|---|---|---|---|
| 1–50 | Foundational Tenant identity, uniqueness, legal identity changes, user associations, lifecycle and administrative controls | TEN-ID-001–023; TEN-LIFE-001–009; TEN-AUTH-001–008; TEN-SUS-001–010; TEN-REA-001–007; TEN-ARC-001–011 | 3–5, 7–9 |
| 51–82 | SaaS/On-Premises responsibility, identity independence and migration boundaries | TEN-DEP-001–006 | 2 |
| 83–93 | Migration/lifecycle separation, post-archival obligations, administrative access, external verification, historical references, communication failure, concurrency, in-flight operations, recovery, idempotency and temporal order | TEN-DEP-005–006; TEN-AUTH-004–008; TEN-DOS-006–011; TEN-DOS-025–031; TEN-ARC-009–011; TEN-HIS-001–016; TEN-RET-001–005 | 2, 5, 8–12 |
| 94–100 | Activation request, review, authorization, execution, terminal outcomes, notifications and independence from product contracting | TEN-ACT-001–031; TEN-AUTH-001–008 | 5–6 |
| 101–107 | Complete lifecycle transition matrix, transition invariants, suspension, reactivation, archival and common effects | TEN-LIFE-001–008; TEN-LIFE-010–011; TEN-SUS-001–010; TEN-REA-001–007; TEN-ARC-001–011; TEN-HIS-001–012 | 4–5, 7–9, 11 |
| 108–117 | Minimum identity dossier, jurisdiction-specific requirements, documentary evidence, pending information, activation blockers, data classification, updates, periodic verification, legal capacity, quality and confidentiality | TEN-DOS-001–099 | 10 |
| 118–128 | Retention categories, legal identity history, administrative cases, evidence, personal data, audit, derived data, Legal Hold, disposition, policy review and case closure | TEN-RET-001–040 | 12 |
| 129 | Cross-cutting consistency review and closure of functional decisions | All applicable requirement families in Sections 2–12 | All sections |

### 14.1 Issue #5 acceptance criteria

The following are the acceptance criteria stated in GitHub Issue #5:

| Acceptance criterion | Requirement IDs | Verification in this document |
|---|---|---|
| Every state and transition is documented. | TEN-LIFE-001–011; TEN-ACT-014–018; TEN-SUS-001–010; TEN-REA-001–007; TEN-ARC-001–011 | Sections 4 and 13 enumerate all four states, every allowed transition and the prohibited transitions. |
| Invalid transitions and uniqueness invariants are specified. | TEN-ID-001–023; TEN-LIFE-001–002; TEN-LIFE-011 | Sections 3 and 4 specify immutable TenantId, SaaS uniqueness, duplicate handling and the complete transition matrix. |
| Historical retention and audit expectations are explicit. | TEN-HIS-001–016; TEN-RET-001–040 | Sections 11 and 12 define immutable history, ordering, retention categories, Legal Hold and disposition. |

### 14.2 Additional approved functional coverage

The following approved decision groups are also consolidated and traced, beyond the three acceptance criteria explicitly listed in the Issue body:

| Functional area | Requirement IDs | Verification |
|---|---|---|
| Activation procedure and independence from product contracting | TEN-ACT-001–031 | Section 6 |
| Suspension and critical-isolation response | TEN-SUS-001–010 | Section 7 |
| Reactivation | TEN-REA-001–007 | Section 8 |
| Archival and terminal behavior | TEN-ARC-001–011 | Section 9 |
| Identity dossier, jurisdictional evidence, verification, legal-capacity cases and data quality | TEN-DOS-001–099 | Section 10 |
| SaaS/On-Premises and migration boundaries | TEN-DEP-001–006 | Section 2 |

### 14.3 Implementation status boundary

This document specifies approved functional behavior; it does not claim that every lifecycle operation or integration is implemented. The SaaS suspension-record creation command and reactivation request/review/authorization/execution Domain/Application workflow and relational persistence are implemented. Request approval requires authoritative cause/evidence verification; execution repeats evidence verification and revalidates incident, legal/administrative and security blockers inside the transaction. Runtime Auth permission, evidence-verification and eligibility adapters deliberately fail closed until their authoritative sources are configured. The broader suspension request/approval workflow and trusted HTTP endpoints remain pending. Initial activation, ordinary/critical suspension orchestration, archival, identity verification, retention automation and other lifecycle integrations are not claimed as complete.

Implementation follows the repository's required **TEST → RED → Source → GREEN → Coverage** workflow. Provider migrations, HTTP contracts, production authorization adapters and technical audit validation remain subject to their downstream issue gates.

## 15. Related project documentation

- [Architecture and Deployment Model](../ARCHITECTURE.md)
- [Functional Model and Tenant–Product Contract Lifecycle](03-FUNCTIONAL-MODEL.md)
- [HTTP, Security and Audit Contracts](04-HTTP-SECURITY-AUDIT.md)
- [Data Model and Persistence](05-DATA-PERSISTENCE.md)
- [Quality, Testing and Operations](07-QUALITY-OPERATIONS.md)
- [Project Roadmap](../../ROADMAP.md)
- [GitHub Issue #5](https://github.com/Kukulcan-Software-Designer/KUKULCAN.SharedKernel.Tenants/issues/5)
