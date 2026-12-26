using Microsoft.EntityFrameworkCore;

namespace Shop.Data;

public class ShopContext : DbContext
{
    public ShopContext(DbContextOptions<ShopContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .ToTable("Product");
        modelBuilder.Entity<Product>()
            .Property(p => p.IsActive)
            .HasDefaultValue(true);

        modelBuilder.Entity<Product>()
            .HasData(
                new Product { Id = new Guid("11111111-1111-1111-1111-111111111111"), Name = "Chair", Stock = 30 },
                new Product { Id = new Guid("22222222-2222-2222-2222-222222222222"), Name = "Table", Stock = 25 });
    }
}
