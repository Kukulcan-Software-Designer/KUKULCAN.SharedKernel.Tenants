using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Database.Abstractions;
using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.Database.Extensions;
using KUKULCAN.SharedKernel.DomainEvents.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Authorization;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using KUKULCAN.SharedKernel.Time;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure;

/// <summary>Registers the Tenants persistence adapters and configured relational provider.</summary>
public static class TenantsInfrastructureServiceRegistration
{
    /// <summary>Registers the central catalogue context and concrete Application persistence ports.</summary>
    public static IServiceCollection AddTenantsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection databaseSection = configuration.GetSection(KukulcanDatabaseOptions.SectionKey);
        string? providerValue = databaseSection["Provider"];
        if (string.IsNullOrWhiteSpace(providerValue)
            || !Enum.TryParse(providerValue, ignoreCase: true, out DatabaseProvider provider)
            || !Enum.IsDefined(provider))
        {
            throw new InvalidOperationException(
                "Tenants database initialization requires a supported provider configured through KUKULCAN__DATABASE__PROVIDER.");
        }

        if (string.IsNullOrWhiteSpace(databaseSection["ConnectionString"]))
        {
            throw new InvalidOperationException(
                "Tenants database initialization requires a connection string configured through KUKULCAN__DATABASE__CONNECTIONSTRING.");
        }

        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddSingleton<ITenantContext, GlobalCatalogTenantContext>();
        services.TryAddSingleton<IDomainEventDispatcher, UnconfiguredDomainEventDispatcher>();
        services.AddKukulcanDbContext<TenantsDbContext>(configuration);
        services.RemoveAll<KukulcanDatabaseStartupInitializer<TenantsDbContext>>();
        services.AddSingleton<KukulcanDatabaseStartupInitializer<TenantsDbContext>>();

        // The Application port owns an explicit Serializable transaction around each command.
        // EF Core's implicit retrying execution strategy cannot safely replay transactions begun outside its delegate.
        services.PostConfigure<KukulcanDatabaseOptions>(options =>
        {
            options.Retry.Enabled = false;
            options.Migration.AutoMigrateOnStartup = false;
            options.Migration.SeedDataOnStartup = false;
        });

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IDeploymentRepository, DeploymentRepository>();
        services.AddScoped<ITenantLegalIdentityRepository, TenantLegalIdentityRepository>();
        services.AddScoped<ITenantReactivationRepository, TenantReactivationRepository>();
        services.TryAddScoped<IReactivationAuthorizationService, UnconfiguredReactivationAuthorizationService>();
        services.TryAddScoped<IReactivationEligibilityChecker, UnconfiguredReactivationEligibilityChecker>();
        services.TryAddScoped<IReactivationEvidenceVerifier, UnconfiguredReactivationEvidenceVerifier>();
        services.AddScoped<IAuditEventWriter, AuditEventWriter>();
        services.AddScoped<KUKULCAN.SharedKernel.Tenants.Application.Abstractions.IUnitOfWork, TenantsUnitOfWork>();
        return services;
    }

    private sealed class GlobalCatalogTenantContext : ITenantContext
    {
        public Guid TenantId => Guid.Empty;
    }

    private sealed class UnconfiguredDomainEventDispatcher : IDomainEventDispatcher
    {
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("A domain-event dispatcher must be registered before Tenants introduces event-producing aggregates.");
    }
}
