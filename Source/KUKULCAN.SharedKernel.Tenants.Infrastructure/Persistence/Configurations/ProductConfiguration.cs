using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.ProductId);
        builder.Property(product => product.ProductId).ValueGeneratedNever();
        builder.Property(product => product.ProductCode)
            .HasConversion(new ValueConverter<ProductCode, string>(code => code.Value, value => ProductCode.Create(value)))
            .HasMaxLength(64).IsRequired();
        builder.Property(product => product.Name).IsRequired();
        builder.Property(product => product.State).HasConversion<string>().IsRequired();
        builder.Property(product => product.Version).IsConcurrencyToken().IsRequired();
        builder.HasIndex(product => product.ProductCode).IsUnique().HasDatabaseName("UX_Products_ProductCode");
    }
}
