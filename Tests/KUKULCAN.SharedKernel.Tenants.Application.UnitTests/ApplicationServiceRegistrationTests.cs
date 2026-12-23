using KUKULCAN.SharedKernel.Results;
using KUKULCAN.SharedKernel.Tenants.Application;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.CreateDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.DeactivateDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.PublishDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Deployments.Commands.ReactivateDeployment;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.CreateProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.DeactivateProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.PublishProduct;
using KUKULCAN.SharedKernel.Tenants.Application.Features.Products.Commands.ReactivateProduct;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Application.UnitTests;

[TestFixture]
public sealed class ApplicationServiceRegistrationTests
{
    [Test]
    public void AddKukulcanTenantsApplication_RegistersAllEightLifecycleHandlers()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Mock.Of<IProductRepository>());
        services.AddSingleton(Mock.Of<IDeploymentRepository>());
        services.AddSingleton(Mock.Of<IUnitOfWork>());
        services.AddSingleton(Mock.Of<IAuditEventWriter>());

        services.AddKukulcanTenantsApplication();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.That(provider.GetRequiredService<IRequestHandler<CreateProductCommand, Result<Guid>>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<PublishProductCommand, Result>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<DeactivateProductCommand, Result>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<ReactivateProductCommand, Result>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<CreateDeploymentCommand, Result<Guid>>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<PublishDeploymentCommand, Result>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<DeactivateDeploymentCommand, Result>>(), Is.Not.Null);
        Assert.That(provider.GetRequiredService<IRequestHandler<ReactivateDeploymentCommand, Result>>(), Is.Not.Null);
    }
}
