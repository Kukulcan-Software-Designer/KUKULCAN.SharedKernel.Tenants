# Initial Architecture — KUKULCAN.SharedKernel.Tenants

## Scope of this scaffold

This commit establishes project boundaries and provider-specific migration assembly boundaries only. It does not define tenant fields, lifecycle rules, identifiers, uniqueness constraints, API routes, authorization policy, database schema, or migration contents.

## Dependency direction

```text
API
 ├── Application
 └── Infrastructure
      ├── Application
      └── KUKULCAN.SharedKernel.Database (NuGet)

Application ──> Domain
Domain ───────> KUKULCAN.SharedKernel (NuGet)

Migrations.SqlServer ──> Infrastructure + EF Core SQL Server provider
Migrations.MySql ──────> Infrastructure + EF Core MySQL provider
Migrations.PostgreSql ─> Infrastructure + EF Core PostgreSQL provider
```

## Database providers

The published `KUKULCAN.SharedKernel.Database` package is provider-neutral and its current NuGet version is 1.1.0. Concrete provider drivers are referenced by the consuming Infrastructure/migration projects, not by the shared database package itself.

## Localization dependency

The existing KUKULCAN internationalization component is a separately hosted Web API/service. The exact NuGet package ID `KUKULCAN.SharedKernel.i18n` does not currently resolve from the public NuGet flat-container feed. A typed HTTP client or another published integration package must be selected after its public contract is confirmed. No local project reference to the i18n service has been introduced.

## Deployment modes

- SaaS deployments use the central Tenants API.
- On-Premises deployments configure and manage one tenant locally, without depending on the central service.

## Deferred design decisions

Tenant aggregate structure, tenant status/lifecycle, tenant identifiers, API contracts, authorization, auditing, soft deletion, localization failure behavior, provider-specific schema parity, and migration strategy remain outside this structural scaffold.
