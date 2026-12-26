using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shop.Data;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product");
        builder.Property(p => p.IsActive)
            .HasDefaultValue(true);

        builder.HasData(
            new Product { Id = new Guid("11111111-1111-1111-1111-111111111111"), Name = "Chair", Stock = 30 },
            new Product { Id = new Guid("22222222-2222-2222-2222-222222222222"), Name = "Table", Stock = 25 },
            new Product { Id = new Guid("33333333-3333-3333-3333-333333333333"), Name = "Shelf", Stock = 28, IsActive = true },
            new Product { Id = new Guid("44444444-4444-4444-4444-444444444444"), Name = "Trial row", Stock = 100, IsActive = true });
    }
}
