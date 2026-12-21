# Integrations and Internationalization

**Document version:** 1.0.0
**Status:** Integration boundaries established; contracts pending
**Last updated:** 2026-12-21

## KUKULCAN components
| Component | Responsibility / integration |
|---|---|
| KUKULCAN.SharedKernel | Shared primitives used by the domain layer. |
| KUKULCAN.SharedKernel.Database | Shared database abstraction and persistence foundation. |
| KUKULCAN.SharedKernel.Auth | User identity and authentication authority; not duplicated by Tenants. |
| KUKULCAN.SharedKernel.HostAuth | Host authentication, context and authorization integration. |
| KUKULCAN.SharedKernel.i18n | Independently hosted internationalization service. |

## Internationalization
Human-readable API messages must be resolved through the KUKULCAN internationalization service under an approved contract. The exact NuGet package ID KUKULCAN.SharedKernel.i18n was not found in the public NuGet feed during initial repository setup. Do not add a package reference to an unpublished package.

Before integration, confirm the service HTTP contract, authentication, resource/key naming, culture negotiation, caching, timeout and failure behavior. A typed HTTP client may be introduced only after that contract is verified.

## Service-to-service integration
SaaS calls to Tenants must use the approved service identity and least privilege. Consumers must not share database credentials or access the Tenants database directly. HTTP contracts are the integration boundary.

## Failure behavior
The design must specify behavior when the internationalization service or other dependencies are unavailable. Do not silently substitute arbitrary hard-coded user-facing text. Operational fallback, retry, timeout and cache policy must be explicit.

## Integration status
The repository scaffold does not yet include a production Auth/HostAuth integration or an i18n client. These are planned integrations whose contracts must be approved before implementation.
