using Microsoft.EntityFrameworkCore;
using Shop.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ShopContext>(opts =>
    opts.UseSqlServer(builder.Configuration.GetConnectionString("shopConnection"),
        options => options.MigrationsAssembly("Shop")));

var app = builder.Build();

app.MapGet("/products", (ShopContext context) => context.Products.OrderBy(p => p.Name).ToList());

app.Run();
