using KUKULCAN.SharedKernel.Database.Configuration;
using KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.UnitTests.Persistence;

[TestFixture]
public sealed class TenantsMigrationsTests
{
    [TestCase(DatabaseProvider.SqlServer, "KUKULCAN.SharedKernel.Tenants.Migrations.SqlServer")]
    [TestCase(DatabaseProvider.PostgresSql, "KUKULCAN.SharedKernel.Tenants.Migrations.PostgreSql")]
    [TestCase(DatabaseProvider.MySql, "KUKULCAN.SharedKernel.Tenants.Migrations.MySql")]
    public void GetAssemblyName_ResolvesTheProviderSpecificAssembly(DatabaseProvider provider, string expected)
        => Assert.That(TenantsMigrations.GetAssemblyName(provider), Is.EqualTo(expected));
}
