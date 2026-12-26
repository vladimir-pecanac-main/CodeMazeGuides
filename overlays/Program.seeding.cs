using Microsoft.EntityFrameworkCore;
using Shop.Data;

var builder = WebApplication.CreateBuilder(args);
var seed = Environment.GetEnvironmentVariable("SEED");

builder.Services.AddDbContext<ShopContext>(opts =>
{
    opts.UseSqlServer(builder.Configuration.GetConnectionString("shopConnection"),
        options => options.MigrationsAssembly("Shop"));

    if (seed is "sync" or "both")
    {
        opts.UseSeeding((context, changed) =>
        {
            Console.WriteLine($"UseSeeding runs, second parameter = {changed}");
            if (!context.Set<Product>().Any(p => p.Name == "Lamp"))
            {
                context.Set<Product>().Add(new Product { Name = "Lamp", Stock = 7, IsActive = true });
                context.SaveChanges();
            }
        });
    }

    if (seed is "async" or "both")
    {
        opts.UseAsyncSeeding(async (context, changed, cancellationToken) =>
        {
            Console.WriteLine($"UseAsyncSeeding runs, second parameter = {changed}");
            if (!await context.Set<Product>().AnyAsync(p => p.Name == "Sofa", cancellationToken))
            {
                context.Set<Product>().Add(new Product { Name = "Sofa", Stock = 2, IsActive = true });
                await context.SaveChangesAsync(cancellationToken);
            }
        });
    }
});

var app = builder.Build();

app.MapGet("/products", (ShopContext context) => context.Products.OrderBy(p => p.Name).ToList());

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<ShopContext>().Database.MigrateAsync();
}

app.Run();
