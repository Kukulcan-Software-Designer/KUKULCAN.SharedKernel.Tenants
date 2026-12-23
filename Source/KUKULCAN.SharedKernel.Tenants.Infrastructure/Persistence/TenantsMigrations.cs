using KUKULCAN.SharedKernel.Database.Configuration;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;

/// <summary>Resolves the provider-specific migration assembly without coupling Infrastructure to migration projects.</summary>
public static class TenantsMigrations
{
    /// <summary>Gets the migration assembly name for the configured provider.</summary>
    public static string GetAssemblyName(DatabaseProvider provider)
        => provider switch
        {
            DatabaseProvider.SqlServer => "KUKULCAN.SharedKernel.Tenants.Migrations.SqlServer",
            DatabaseProvider.PostgresSql => "KUKULCAN.SharedKernel.Tenants.Migrations.PostgreSql",
            DatabaseProvider.MySql => "KUKULCAN.SharedKernel.Tenants.Migrations.MySql",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported Tenants database provider.")
        };
}
