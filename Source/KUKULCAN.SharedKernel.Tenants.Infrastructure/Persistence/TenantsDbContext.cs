using KUKULCAN.SharedKernel.Database.Abstractions;
using KUKULCAN.SharedKernel.Abstractions;
using KUKULCAN.SharedKernel.Database;
using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.Database.Interceptors;
using KUKULCAN.SharedKernel.DomainEvents.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Options;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;

/// <summary>EF Core context for the central SaaS tenant catalogue persistence boundary.</summary>
public class TenantsDbContext : KukulcanDbContextBase
{
    private readonly KukulcanDatabaseOptions _databaseOptions;
    /// <summary>Initializes the context using the configured KUKULCAN database provider.</summary>
    public TenantsDbContext(IOptions<KukulcanDatabaseOptions> options, ITenantContext tenantContext,
        IClock clock, IDomainEventDispatcher domainEventDispatcher, SlowQueryInterceptor? slowQueryInterceptor = null)
        : base(options, tenantContext, clock, domainEventDispatcher, slowQueryInterceptor)
    {
        _databaseOptions = options.Value;
    }

    /// <summary>Gets the Product aggregates.</summary>
    public DbSet<Product> Products => Set<Product>();
    /// <summary>Gets the Deployment aggregates.</summary>
    public DbSet<Deployment> Deployments => Set<Deployment>();
    /// <summary>Gets durable SaaS Deployment uniqueness reservations.</summary>
    public DbSet<SaaSDeploymentReservation> SaaSDeploymentReservations => Set<SaaSDeploymentReservation>();
    /// <summary>Gets immutable audit-event records.</summary>
    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();
    /// <summary>Gets per-aggregate audit sequence allocators.</summary>
    public DbSet<AggregateAuditSequence> AggregateAuditSequences => Set<AggregateAuditSequence>();

    /// <inheritdoc />
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        RelationalOptionsExtension? relationalOptions = optionsBuilder.Options.Extensions
            .OfType<RelationalOptionsExtension>()
            .FirstOrDefault();
        if (relationalOptions is null) return;

        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder)
            .AddOrUpdateExtension(relationalOptions.WithMigrationsAssembly(TenantsMigrations.GetAssemblyName(_databaseOptions.Provider)));
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Reapply this assembly explicitly so derived test/design-time contexts retain the module mappings.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenantsDbContext).Assembly);
        ApplyCanonicalCodeCollations(modelBuilder);
    }

    private void ApplyCanonicalCodeCollations(ModelBuilder modelBuilder)
    {
        string? collation = Database.ProviderName switch
        {
            string name when name.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) => "Latin1_General_100_BIN2",
            string name when name.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) => "C",
            string name when name.Contains("MySql", StringComparison.OrdinalIgnoreCase) => "utf8mb4_bin",
            _ => null
        };

        if (collation is null) return;

        modelBuilder.Entity<Product>().Property(product => product.ProductCode).UseCollation(collation);
        modelBuilder.Entity<Deployment>().Property(deployment => deployment.DeploymentCode).UseCollation(collation);
    }
}
