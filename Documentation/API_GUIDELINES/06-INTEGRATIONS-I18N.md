# Integrations and Internationalization

**Document version:** 1.0.1
**Status:** Integration boundaries aligned with approved M1 principles; detailed contracts pending
**Last updated:** 2026-12-21

## KUKULCAN components
| Component | Responsibility / integration |
|---|---|
| KUKULCAN.SharedKernel | Shared primitives used by the domain layer. |
| KUKULCAN.SharedKernel.Database | Shared database abstraction and persistence foundation, used internally by Tenants. |
| KUKULCAN.SharedKernel.Auth | User identity and authentication authority; not duplicated by Tenants. |
| KUKULCAN.SharedKernel.HostAuth | Host authentication, context and authorization integration. |
| KUKULCAN.SharedKernel.i18n | Independently hosted internationalization service. |
| KUKULCAN.SharedKernel.Tenants | Independent SaaS tenant catalogue service and sole authority for SaaS tenant records. |

## Approved Tenants integration boundary
- Tenants is independently deployable and operable from consuming products.
- SaaS consumers access the catalogue through its HTTP API only. Direct database/persistence access is prohibited.
- SaaS installations explicitly configure SaaS mode and require Tenants availability to complete host startup.
- If Tenants is unavailable during startup, the SaaS host must not enable the application and must show an error screen identifying the unavailable service.
- If Tenants becomes unavailable after successful startup, the approved runtime fail-safe policy applies.
- On-Premises installations explicitly configure On-Premises mode and resolve/administer their single protected tenant locally, without central Tenants or Internet dependency.

## Internationalization
Human-readable API messages must be resolved through the KUKULCAN internationalization service under an approved contract. The exact NuGet package ID KUKULCAN.SharedKernel.i18n was not found in the public NuGet feed during initial repository setup. Do not add a package reference to an unpublished package.

Before integration, confirm the service HTTP contract, authentication, resource/key naming, culture negotiation, caching, timeout and failure behavior. A typed HTTP client may be introduced only after that contract is verified.

## Service-to-service integration
SaaS calls to Tenants must use the approved service identity and least privilege. Consumers must not share database credentials or access the Tenants database directly. HTTP contracts are the integration boundary.

## Failure behavior
The design must specify behavior when the internationalization service or other dependencies are unavailable. Tenants is not an optional dependency for completing SaaS host startup. The specific startup check, timeout/retry behavior, error code, error-screen presentation and runtime HTTP mapping remain to be specified in the relevant technical contracts. Do not silently substitute arbitrary hard-coded user-facing text.

## Integration status
The repository scaffold does not yet include a production Auth/HostAuth integration, an i18n client or the SaaS Tenants startup dependency check. These are planned integrations whose contracts must be approved before implementation.
