using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.API.Integration;

/// <summary>
/// Verifies the minimal operational contract exposed by the API host.
/// </summary>
[TestFixture]
public sealed class HealthEndpointTests
{
    /// <summary>
    /// Ensures the liveness endpoint responds with the service identity and healthy status.
    /// </summary>
    [Test]
    public async Task GetLiveHealth_ReturnsHealthyResponse()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/health/live");

        Assert.That(response.IsSuccessStatusCode, Is.True);
        string body = await response.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain("KUKULCAN.SharedKernel.Tenants"));
        Assert.That(body, Does.Contain("Healthy"));
    }
}
