using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace KUKULCAN.SharedKernel.Tenants.Application;

/// <summary>Registers the Tenants Application services and request handlers.</summary>
public static class ApplicationServiceRegistration
{
    /// <summary>Adds the Tenants Application layer to the dependency injection container.</summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The configured service collection.</returns>
    public static IServiceCollection AddKukulcanTenantsApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(ApplicationServiceRegistration).Assembly));

        return services;
    }
}
