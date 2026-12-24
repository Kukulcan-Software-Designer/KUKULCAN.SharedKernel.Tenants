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

/// <summary>EF Core context for the tenant catalogue persistence boundary.</summary>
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

    /// <summary>Gets tenant identities for the active catalogue authority.</summary>
    public DbSet<Tenant> Tenants => Set<Tenant>();
    /// <summary>Gets SaaS-only tenant lifecycle records.</summary>
    public DbSet<SaaSTenantLifecycle> SaaSTenantLifecycles => Set<SaaSTenantLifecycle>();
    /// <summary>Gets immutable SaaS Tenant suspension records.</summary>
    public DbSet<TenantSuspension> TenantSuspensions => Set<TenantSuspension>();
    /// <summary>Gets Tenant reactivation administrative requests.</summary>
    public DbSet<TenantReactivationRequest> TenantReactivationRequests => Set<TenantReactivationRequest>();
    /// <summary>Gets stable Tenant legal identities.</summary>
    public DbSet<TenantLegalIdentity> TenantLegalIdentities => Set<TenantLegalIdentity>();
    /// <summary>Gets immutable Tenant legal identity versions.</summary>
    public DbSet<TenantLegalIdentityVersion> TenantLegalIdentityVersions => Set<TenantLegalIdentityVersion>();
    /// <summary>Gets stable Tenant location identities.</summary>
    public DbSet<TenantLocation> TenantLocations => Set<TenantLocation>();
    /// <summary>Gets immutable Tenant location versions.</summary>
    public DbSet<TenantLocationVersion> TenantLocationVersions => Set<TenantLocationVersion>();
    /// <summary>Gets version-specific Tenant location purposes.</summary>
    public DbSet<TenantLocationVersionPurpose> TenantLocationVersionPurposes => Set<TenantLocationVersionPurpose>();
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
        // SQL Server and PostgreSQL support a schema namespace inside the configured database.
        // MySQL treats schema as an alias for database, so setting a default schema here would
        // redirect every table to a database named "Tenants". As in i18n, MySQL uses the database
        // selected by the connection string and leaves EF table schemas unset.
        if (_databaseOptions.Provider != DatabaseProvider.MySql)
            modelBuilder.HasDefaultSchema("Tenants");

        base.OnModelCreating(modelBuilder);
        // Reapply this assembly explicitly so derived test/design-time contexts retain the module mappings.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenantsDbContext).Assembly);
        ApplyCanonicalCodeCollations(modelBuilder);
        ApplyCurrentLegalIdentifierUniqueness(modelBuilder);
        ApplyCurrentLocationDesignationUniqueness(modelBuilder);
        ApplyOpenReactivationRequestUniqueness(modelBuilder);
        ApplyProviderSpecificCheckConstraintQuoting(modelBuilder);
    }

    private void ApplyCurrentLegalIdentifierUniqueness(ModelBuilder modelBuilder)
    {
        if (Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) == true)
        {
            modelBuilder.Entity<TenantLegalIdentityVersion>()
                .HasIndex(version => new
                    { version.JurisdictionCode, version.IdentifierType, version.CurrentNormalizedIdentifier })
                .HasFilter("[CurrentNormalizedIdentifier] IS NOT NULL");
            modelBuilder.Entity<TenantLegalIdentityVersion>()
                .HasIndex(version => version.CurrentVersionIdentityId)
                .HasFilter("[CurrentVersionIdentityId] IS NOT NULL");
        }
    }

    private void ApplyCurrentLocationDesignationUniqueness(ModelBuilder modelBuilder)
    {
        if (Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) != true)
            return;

        modelBuilder.Entity<TenantLocationVersion>()
            .HasIndex(version => version.CurrentVersionTenantLocationId)
            .HasFilter("[CurrentVersionTenantLocationId] IS NOT NULL");
        modelBuilder.Entity<TenantLocationVersion>()
            .HasIndex(version => version.CurrentMainTenantId)
            .HasFilter("[CurrentMainTenantId] IS NOT NULL");
        modelBuilder.Entity<TenantLocationVersionPurpose>()
            .HasIndex(purpose => purpose.CurrentLegalTenantId)
            .HasFilter("[CurrentLegalTenantId] IS NOT NULL");
    }

    private void ApplyOpenReactivationRequestUniqueness(ModelBuilder modelBuilder)
    {
        if (Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) != true)
            return;

        modelBuilder.Entity<TenantReactivationRequest>()
            .HasIndex(request => request.OpenTenantId)
            .HasFilter("[OpenTenantId] IS NOT NULL");
    }

    private void ApplyProviderSpecificCheckConstraintQuoting(ModelBuilder modelBuilder)
    {
        if (Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) != true)
            return;

        modelBuilder.Entity<SaaSTenantLifecycle>().ToTable("SaaSTenantLifecycle", table =>
            table.HasCheckConstraint("CK_SaaSTenantLifecycle_Profile_SaaS", "\"Profile\" = 1"));
        modelBuilder.Entity<TenantLegalIdentityVersion>().ToTable("TenantLegalIdentityVersions", table =>
        {
            table.HasCheckConstraint("CK_TenantLegalIdentityVersions_VersionNumber", "\"VersionNumber\" > 0");
            table.HasCheckConstraint("CK_TenantLegalIdentityVersions_Validity",
                "\"ValidUntilUtc\" IS NULL OR \"ValidUntilUtc\" > \"ValidFromUtc\"");
        });
        modelBuilder.Entity<TenantLocationVersion>().ToTable("TenantLocationVersions", table =>
        {
            table.HasCheckConstraint("CK_TenantLocationVersions_VersionNumber", "\"VersionNumber\" > 0");
            table.HasCheckConstraint("CK_TenantLocationVersions_Validity",
                "\"ValidUntilUtc\" IS NULL OR \"ValidUntilUtc\" > \"ValidFromUtc\"");
        });
        modelBuilder.Entity<TenantLocationVersionPurpose>().ToTable("TenantLocationVersionPurposes", table =>
            table.HasCheckConstraint("CK_TenantLocationVersionPurposes_Purpose", "\"Purpose\" IN (1, 2, 3)"));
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
        modelBuilder.Entity<TenantLegalIdentity>().Property(identity => identity.JurisdictionCode).UseCollation(collation);
        modelBuilder.Entity<TenantLegalIdentity>().Property(identity => identity.IdentifierType).UseCollation(collation);
        modelBuilder.Entity<TenantLegalIdentityVersion>().Property(version => version.JurisdictionCode).UseCollation(collation);
        modelBuilder.Entity<TenantLegalIdentityVersion>().Property(version => version.IdentifierType).UseCollation(collation);
        modelBuilder.Entity<TenantLegalIdentityVersion>().Property(version => version.NormalizedIdentifier).UseCollation(collation);
        modelBuilder.Entity<TenantLegalIdentityVersion>().Property(version => version.CurrentNormalizedIdentifier).UseCollation(collation);
    }
}
