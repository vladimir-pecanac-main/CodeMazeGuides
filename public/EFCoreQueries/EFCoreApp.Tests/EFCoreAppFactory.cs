using Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EFCoreApp.Tests;

// Runs the application with SQLite in memory instead of SQL Server. Every factory has its own database.
public class EFCoreAppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.ConfigureTestServices(services =>
        {
            services.RemoveDbContext<ApplicationContext>();
            services.AddDbContext<ApplicationContext>(opts => opts.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        // The migrations are written for SQL Server, so SQLite creates the tables from the model.
        scope.ServiceProvider.GetRequiredService<ApplicationContext>().Database.EnsureCreated();

        return host;
    }

    // A fresh context, so that a test reads what is in the database and not what is tracked.
    public T InDatabase<T>(Func<ApplicationContext, T> read)
    {
        using var scope = Services.CreateScope();

        return read(scope.ServiceProvider.GetRequiredService<ApplicationContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}
