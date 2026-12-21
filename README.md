# KUKULCAN.SharedKernel.Tenants

A centralized Web API for managing tenant information, supporting multi-tenant SaaS architectures and independent On-Premises deployments across the KUKULCAN ecosystem.

## Architecture

The solution targets .NET 10 and follows a layered architecture:

- **API** — ASP.NET Core Web API host and HTTP boundary.
- **Application** — use cases and application orchestration.
- **Domain** — tenant domain model and business invariants.
- **Infrastructure** — persistence and external integrations.
- **Migrations** — provider-specific EF Core migration assemblies for SQL Server, MySQL and PostgreSQL.

`KUKULCAN.SharedKernel` provides the shared domain primitives. `KUKULCAN.SharedKernel.Database` provides the persistence foundation; concrete EF Core provider packages remain in this consuming solution's Infrastructure and migration projects.

## Deployment model

- **SaaS:** tenant catalogue and management are provided by the centralized Tenants API.
- **On-Premises:** a single tenant is configured during installation and managed by the deployed application. This mode must not require connectivity to the centralized SaaS Tenants API.

These are distinct deployment modes and must not be conflated into a mandatory central dependency.

## Internationalization

All human-readable text returned by the API must be resolved through the KUKULCAN internationalization service. At the time this skeleton was created, `KUKULCAN.SharedKernel.i18n` is an independently hosted Web API/service in the local ecosystem repository; no NuGet package with that exact package ID is published on nuget.org. Therefore, no nonexistent package reference has been added. The supported service integration contract/client must be established before implementing externally visible localized responses.

## Build and test

```bash
dotnet restore KUKULCAN.SharedKernel.Tenants.slnx
dotnet build KUKULCAN.SharedKernel.Tenants.slnx --no-restore
dotnet test KUKULCAN.SharedKernel.Tenants.slnx --no-build
```

The initial structure intentionally contains no tenant business logic, persistence model, database migrations, authentication policy or HTTP business endpoints. Those require their respective functional and technical contracts and will be implemented using the agreed RED → Source → GREEN → Coverage workflow.

## Documentation

The documentation set is maintained in Markdown and extended OpenDocument Text (ODT) formats.

- [Documentation index](Documentation/README.md)
- [API Guidelines](Documentation/API_GUIDELINES.md)
- [Architecture and deployment model](Documentation/ARCHITECTURE.md)
- [Project roadmap](ROADMAP.md)

Markdown files provide concise, reviewable references. ODT companions contain expanded explanations, tables and diagrams, together with a cover, revision history, table of contents and numbered content pages. All documents distinguish approved decisions from planned or pending behavior.
