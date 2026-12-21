# HTTP, Security and Audit Contracts

**Document version:** 1.0.0
**Status:** Contract requirements; endpoint and policy details pending M4
**Last updated:** 2026-12-21

## HTTP contract principles
- Publish explicit, versioned request and response DTOs.
- Keep transport contracts separate from domain and persistence entities.
- Use consistent validation and error representations.
- Define idempotency and concurrency behavior for state-changing operations.
- Publish OpenAPI for approved endpoints.
- Never expose connection strings, credentials, internal stack traces or persistence details.

## Security boundaries
The service is not an authentication authority. SaaS management operations must require an approved service-to-service identity and authorization policy. The host must establish trusted product/deployment context. Client-provided tenant, product or actor claims must not be accepted as authoritative without validation.

On-Premises tenant resolution is local and protected. The login request does not select or override the configured tenant.

## Authorization model
Authorization must be delegated to approved KUKULCAN Auth/HostAuth contracts. The Tenants API should enforce operation-level authorization and tenant/product/deployment scope. Exact scopes, permissions, service identity and error mapping remain pending Issue #11.

## Audit requirements
The design must identify auditable actions, minimum actor/context fields, correlation identifiers, timestamps, before/after information, retention and tamper-resistance requirements. Audit data must not be treated as an authorization source.

## Error and status behavior
The final contract must define status codes and a stable error envelope for validation failures, missing resources, conflicts, forbidden operations, dependency failures and unexpected errors. Do not select exact codes or message keys until Issue #12 closes the contract.

## Threats to address
Cross-product or cross-deployment access; tenant ID substitution; forged actor/service identity; over-privileged service credentials; information leakage; replay or duplicate state changes; unaudited lifecycle operations.
