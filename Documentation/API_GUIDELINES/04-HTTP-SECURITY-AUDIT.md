# HTTP, Security and Audit Contracts

**Document version:** 1.0.1
**Status:** Contract requirements aligned with approved M1 boundaries; endpoint and policy details pending M4
**Last updated:** 2026-12-21

## HTTP contract principles
- Publish explicit, versioned request and response DTOs.
- Keep transport contracts separate from domain and persistence entities.
- Use consistent validation and error representations.
- Define idempotency and concurrency behavior for state-changing operations.
- Publish OpenAPI for approved endpoints.
- Never expose connection strings, credentials, internal stack traces or persistence details.
- The Tenants HTTP API is the only SaaS consumer boundary; direct database access is prohibited.

## Security boundaries
The service is not an authentication authority. SaaS management operations must require an approved service-to-service identity and authorization policy. SaaS product hosts must establish trusted product/deployment context and call the central Tenants HTTP API; caller-supplied tenant, product or actor claims must not be accepted as authoritative without validation.

Each installation explicitly configures SaaS or On-Premises mode. The host must not infer or automatically switch modes. The central SaaS catalogue is the sole authority for SaaS tenant records; product-local shadow catalogues or substitute identities are not permitted.

A SaaS host must verify Tenants availability before completing startup. If unavailable, it must not enable the application and must display an error screen identifying the unavailable service. If the service becomes unavailable after startup, runtime operations follow the approved fail-safe policy. Exact status codes, error envelope and operational mechanics remain pending the corresponding contracts.

On-Premises tenant resolution is local and protected. Exactly one tenant is configured during installation; the login request does not select or override it, and ordinary operation does not require Internet or central Tenants availability.

## Authorization model
Authorization must be delegated to approved KUKULCAN Auth/HostAuth contracts. The Tenants API should enforce operation-level authorization and tenant/product/deployment scope. Exact scopes, permissions, service identity and error mapping remain pending Issue #11.

## Audit requirements
The design must identify auditable actions, minimum actor/context fields, correlation identifiers, timestamps, before/after information, retention and tamper-resistance requirements. Audit data must not be treated as an authorization source.

## Error and status behavior
The final contract must define status codes and a stable error envelope for validation failures, missing resources, conflicts, forbidden operations, dependency failures and unexpected errors. It must also define how a SaaS host communicates a Tenants startup dependency failure. Do not select exact codes or message keys until Issue #12 closes the contract.

## Threats to address
Cross-product or cross-deployment access; tenant ID substitution; forged actor/service identity; over-privileged service credentials; information leakage; replay or duplicate state changes; unaudited lifecycle operations; direct persistence access bypassing the HTTP boundary.
