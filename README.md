# KUKULCAN.SharedKernel.Tenants

An independently deployable central Web API that owns the authoritative tenant catalogue for SaaS deployments in the KUKULCAN ecosystem, while preserving independent single-tenant On-Premises installations.

## Approved architecture principles

- **Independent service:** the central SaaS Tenants service is deployed and operated separately from consuming products.
- **HTTP-only SaaS consumption:** SaaS consumers use the Tenants HTTP API; direct database or persistence access is prohibited.
- **Single SaaS authority:** the central catalogue is the sole authority for SaaS tenant records. Product-local shadow catalogues and substitute identities are prohibited.
- **Explicit deployment mode:** every installation explicitly configures SaaS or On-Premises mode. No automatic detection, switching or failure-triggered fallback is permitted.
- **SaaS startup gate:** a SaaS host cannot complete startup or enable the application unless central Tenants is available. If unavailable, it must display an error screen identifying the service failure.
- **Runtime outage policy:** if Tenants becomes unavailable after successful startup, operations requiring central tenant resolution/validation fail safely. Unrelated operations may continue only while isolation, security and consistency remain intact.
- **On-Premises independence:** each On-Premises installation configures and protects exactly one tenant during installation and resolves/administers it locally, without Internet or central Tenants dependency.
- **Login tenant selection:** SaaS login uses username, password and a tenant selector; On-Premises login uses username and password, with the tenant supplied by protected local installation configuration.
- **SaaS product subscriptions:** one global company catalogue; a company may contract multiple products, and each product selector shows only its subscribed companies.
- **SaaS deployment:** one shared deployment per product serves all subscribed tenants and is maintained on the latest application and SharedKernel library versions.
- **On-Premises deployments:** each customer installation is independent. For `xx.yy.zzz`, `xx` major-version and `yy` feature updates are paid; only `zzz` security updates are free and automatically downloaded by the installed, daily-checking, JSON-configurable `KUKULCAN.UPGRADES` service.
- **Distinct identity dimensions:** Product, Deployment and Tenant identities are separate; exact relational identifiers and constraints remain subject to the downstream design issues.

## Solution structure

The solution targets .NET 10 and follows a layered architecture:
- **API** — ASP.NET Core Web API host and HTTP boundary.
- **Application** — use cases and application orchestration.
- **Domain** — tenant domain model and business invariants.
- **Infrastructure** — persistence and external integrations.
- **Migrations** — provider-specific EF Core migration assemblies for SQL Server, MySQL and PostgreSQL.

`KUKULCAN.SharedKernel` provides shared domain primitives. `KUKULCAN.SharedKernel.Database` provides the persistence foundation; concrete EF Core provider packages remain in this solution's Infrastructure and migration projects.

## Responsibility boundaries

Tenants owns the SaaS tenant catalogue and its administration. It is not an identity provider, user manager, RBAC authority, session server or owner of product business data. Those responsibilities belong to Auth, HostAuth and consuming products, as applicable.

## Internationalization

All human-readable text returned by the API must be resolved through the KUKULCAN internationalization service. At the time this skeleton was created, `KUKULCAN.SharedKernel.i18n` is an independently hosted Web API/service in the local ecosystem repository; no NuGet package with that exact package ID is published on nuget.org. Therefore, no nonexistent package reference has been added. The supported service integration contract/client must be established before implementing externally visible localized responses.

## Build and test

```bash
dotnet restore KUKULCAN.SharedKernel.Tenants.slnx
dotnet build KUKULCAN.SharedKernel.Tenants.slnx --no-restore
dotnet test KUKULCAN.SharedKernel.Tenants.slnx --no-build
```

The initial structure intentionally contains no tenant business logic, persistence model, database migrations, authentication policy, SaaS startup dependency check or HTTP business endpoints. Those require their respective functional and technical contracts and will be implemented using the agreed RED → Source → GREEN → Coverage workflow.

## Documentation

The documentation set is maintained in Markdown and extended OpenDocument Text (ODT) formats.
- [Documentation index](Documentation/README.md)
- [API Guidelines](Documentation/API_GUIDELINES.md)
- [Architecture and deployment model](Documentation/ARCHITECTURE.md)
- [Project roadmap](ROADMAP.md)

Markdown files provide concise, reviewable references. ODT companions contain expanded explanations, tables and diagrams, together with a cover, revision history, table of contents and numbered content pages. All documents distinguish approved decisions from planned or pending behavior.
