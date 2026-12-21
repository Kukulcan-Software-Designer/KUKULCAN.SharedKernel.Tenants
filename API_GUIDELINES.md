# API Guidelines

**Document version:** 1.0.0
**Status:** Initial guidelines; detailed HTTP contract pending Issue #10
**Last updated:** 2026-12-21

## 1. Contract-first development
Define and review the HTTP contract before implementing endpoints. Publish versioned OpenAPI and explicit request/response DTOs. Do not expose domain entities, EF Core entities or database implementation details.

## 2. Resource and route design
Use resource-oriented, plural nouns and a consistent API version prefix once the versioning policy is approved. Keep route naming predictable and avoid encoding authorization decisions in route shape. The exact route set is not yet approved.

## 3. DTO and validation rules
- Use dedicated request and response DTOs.
- Validate required fields, formats, lengths and cross-field rules at the application boundary.
- Never accept server-owned identifiers, audit metadata or trusted context as client authority.
- Return only fields authorized for the caller.
- Define pagination, filtering and sorting contracts before exposing collection endpoints.

## 4. Security and tenant context
- Require approved service-to-service authentication for SaaS management operations.
- Authorize every operation and validate product/deployment/tenant scope.
- Do not trust caller-supplied tenant or product identifiers without binding them to authenticated context.
- Never expose secrets, connection strings or internal exception details.
- On-Premises tenant context comes from protected local configuration, not login input.

## 5. HTTP behavior
Define status codes, error envelope, concurrency, idempotency, pagination and retry semantics consistently. Exact status-code mapping is a contract decision and must be closed before endpoint implementation.

## 6. Localization
Keep machine-readable error codes stable. Resolve human-readable messages through the approved KUKULCAN i18n service contract. Do not hard-code translated text in controllers or add an unpublished NuGet package.

## 7. Observability
Propagate correlation identifiers. Log operation outcomes without secrets. Record privileged tenant lifecycle actions using the approved audit model. Do not use diagnostic logs as a replacement for audit records.

## 8. Testing and review checklist
- Contract and OpenAPI updated.
- Positive, negative, boundary and authorization tests written first.
- Cross-tenant and cross-deployment access tests included.
- Validation and error behavior asserted.
- Localization and dependency-failure behavior covered.
- No persistence entities or secrets leak into the response.
- TEST → RED → Source → GREEN → Coverage completed.

## 9. Implementation status
These guidelines define the intended engineering standard. They do not authorize implementing unapproved routes or business rules. Track the detailed contract in Issues #10–#12 before adding tenant endpoints.
