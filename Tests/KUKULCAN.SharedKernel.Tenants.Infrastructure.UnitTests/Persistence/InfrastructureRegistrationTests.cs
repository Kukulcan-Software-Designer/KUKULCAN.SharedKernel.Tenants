using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Infrastructure;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Auditing;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Repositories;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using KUKULCAN.SharedKernel.Database.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class InfrastructureRegistrationTests
{
    [Test]
    public void AddTenantsInfrastructure_RegistersConcretePersistenceAdapters()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Kukulcan:Database:Provider"] = "SqlServer",
            ["Kukulcan:Database:ConnectionString"] = "Server=localhost;Database=Tenants;User Id=sa;Password=Test_password_123!;TrustServerCertificate=True",
            ["Kukulcan:Database:Retry:Enabled"] = "true",
            ["Kukulcan:Database:Migration:AutoMigrateOnStartup"] = "true",
            ["Kukulcan:Database:Migration:SeedDataOnStartup"] = "true"
        }).Build();
        ServiceCollection services = new();
        services.AddLogging();

        services.AddTenantsInfrastructure(configuration);

        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(TenantsDbContext)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IProductRepository) && descriptor.ImplementationType == typeof(ProductRepository)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IDeploymentRepository) && descriptor.ImplementationType == typeof(DeploymentRepository)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IAuditEventWriter) && descriptor.ImplementationType == typeof(AuditEventWriter)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IUnitOfWork) && descriptor.ImplementationType == typeof(TenantsUnitOfWork)), Is.True);
        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
        Assert.That(provider.GetRequiredService<IOptions<KukulcanDatabaseOptions>>().Value.Retry.Enabled, Is.False);
        Assert.That(provider.GetRequiredService<IOptions<KukulcanDatabaseOptions>>().Value.Migration.AutoMigrateOnStartup, Is.False);
        Assert.That(provider.GetRequiredService<IOptions<KukulcanDatabaseOptions>>().Value.Migration.SeedDataOnStartup, Is.False);
        using IServiceScope scope = provider.CreateScope();
        TenantsDbContext context = scope.ServiceProvider.GetRequiredService<TenantsDbContext>();
        Assert.That(context.Model.FindEntityType("KUKULCAN.SharedKernel.Tenants.Domain.Entities.Product"), Is.Not.Null);
    }

    [TestCase(null)]
    [TestCase("Oracle")]
    public void AddTenantsInfrastructure_RejectsMissingOrUnsupportedProvider(string? providerValue)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Kukulcan:Database:Provider"] = providerValue,
            ["Kukulcan:Database:ConnectionString"] = "Server=localhost;Database=Tenants;User Id=sa;Password=Test_password_123!;TrustServerCertificate=True"
        }).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddTenantsInfrastructure(configuration));
    }
}
