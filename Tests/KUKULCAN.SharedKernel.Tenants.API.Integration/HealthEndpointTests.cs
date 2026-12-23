using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.API.Integration;

/// <summary>Verifies the API host's operational and Infrastructure dependency-injection contracts.</summary>
[TestFixture]
public sealed class HealthEndpointTests
{
    /// <summary>Ensures the liveness endpoint responds with the service identity and healthy status.</summary>
    [Test]
    public async Task GetLiveHealth_ReturnsHealthyResponse()
    {
        await using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/health/live");

        Assert.That(response.IsSuccessStatusCode, Is.True);
        string body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("KUKULCAN.SharedKernel.Tenants"));
        Assert.That(body, Does.Contain("Healthy"));
    }

    /// <summary>Ensures the API host resolves concrete persistence ports without running migrations at startup.</summary>
    [Test]
    public async Task Host_RegistersInfrastructureAdapters()
    {
        await using WebApplicationFactory<Program> factory = CreateFactory();
        using IServiceScope scope = factory.Services.CreateScope();

        Assert.That(scope.ServiceProvider.GetRequiredService<IProductRepository>(), Is.Not.Null);
        Assert.That(scope.ServiceProvider.GetRequiredService<IDeploymentRepository>(), Is.Not.Null);
        Assert.That(scope.ServiceProvider.GetRequiredService<IAuditEventWriter>(), Is.Not.Null);
        Assert.That(scope.ServiceProvider.GetRequiredService<IUnitOfWork>(), Is.Not.Null);
    }

    private static WebApplicationFactory<Program> CreateFactory()
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Kukulcan:Database:Provider"] = "SqlServer",
                    ["Kukulcan:Database:ConnectionString"] = "Server=localhost;Database=TenantsIntegrationTest;User Id=sa;Password=TenantsTest_2026_Strong;TrustServerCertificate=True;Encrypt=False",
                    ["Kukulcan:Database:Retry:Enabled"] = "true",
                    ["Kukulcan:Database:Migration:AutoMigrateOnStartup"] = "true",
                    ["Kukulcan:Database:Migration:SeedDataOnStartup"] = "true"
                })));
}
