using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.Tenants.Infrastructure;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KUKULCAN.SharedKernel.Tenants.Migrations.PostgreSql;

/// <summary>
/// Creates <see cref="TenantsDbContext"/> for PostgreSql EF Core design-time operations.
/// </summary>
public sealed class TenantsDbContextDesignTimeFactory : IDesignTimeDbContextFactory<TenantsDbContext>
{
    /// <inheritdoc />
    public TenantsDbContext CreateDbContext(string[] args)
    {
        string? connectionString = Environment.GetEnvironmentVariable(
            "KUKULCAN__DATABASE__CONNECTIONSTRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "KUKULCAN__DATABASE__CONNECTIONSTRING must be configured for EF Core design-time operations.");
        }

        var configuration = new ConfigurationManager();
        configuration["Kukulcan:Database:Provider"] = nameof(DatabaseProvider.PostgresSql);
        configuration["Kukulcan:Database:ConnectionString"] = connectionString;

        ServiceProvider serviceProvider = new ServiceCollection()
            .AddLogging()
            .AddTenantsInfrastructure(configuration)
            .BuildServiceProvider();

        return serviceProvider.GetRequiredService<TenantsDbContext>();
    }
}
