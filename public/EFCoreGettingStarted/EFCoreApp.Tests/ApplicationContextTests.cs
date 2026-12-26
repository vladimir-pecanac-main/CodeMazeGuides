using EFCoreApp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EFCoreApp.Tests;

// The options name a server that does not exist: every test here reads the model only.
public class ApplicationContextTests
{
    private const string ConnectionString = "Server=not-used;Database=CodeMaze";

    [Fact]
    public void WhenTheContextHasADbSetProperty_ThenTheTableHasTheNameOfTheProperty()
    {
        using var context = new ApplicationContext(
            new DbContextOptionsBuilder<ApplicationContext>().UseSqlServer(ConnectionString).Options);

        var student = context.Model.FindEntityType(typeof(Student))!;

        Assert.Equal("Students", student.GetTableName());
    }

    [Fact]
    public void WhenTheContextHasNoDbSetProperty_ThenTheTableHasTheNameOfTheClass()
    {
        using var context = new ContextWithoutDbSet(
            new DbContextOptionsBuilder<ContextWithoutDbSet>().UseSqlServer(ConnectionString).Options);

        var student = context.Model.FindEntityType(typeof(Student))!;

        Assert.Equal("Student", student.GetTableName());
    }

    [Fact]
    public void WhenAPropertyIsNamedClassNamePlusId_ThenItIsThePrimaryKey()
    {
        using var context = new ApplicationContext(
            new DbContextOptionsBuilder<ApplicationContext>().UseSqlServer(ConnectionString).Options);

        var key = context.Model.FindEntityType(typeof(Student))!.FindPrimaryKey()!;

        Assert.Equal(nameof(Student.StudentId), Assert.Single(key.Properties).Name);
        Assert.Equal("PK_Students", key.GetName());
    }

    [Fact]
    public void WhenTwoContextsUseTheGenericOptions_ThenBothAreCreated()
    {
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationContext>(opts => opts.UseSqlServer(ConnectionString));
        services.AddDbContext<ContextWithoutDbSet>(opts => opts.UseSqlServer(ConnectionString));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ApplicationContext>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ContextWithoutDbSet>());
    }

    [Fact]
    public void WhenTwoContextsUseTheNonGenericOptions_ThenTheFirstOneFails()
    {
        var services = new ServiceCollection();
        services.AddDbContext<NonGenericContext>(opts => opts.UseSqlServer(ConnectionString));
        services.AddDbContext<ContextWithoutDbSet>(opts => opts.UseSqlServer(ConnectionString));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var exception = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<NonGenericContext>());

        Assert.Contains("must be a DbContextOptions<NonGenericContext>", exception.Message);
    }

    [Fact]
    public void WhenAddDbContextPoolIsUsed_ThenTheSameInstanceIsUsedAgain()
    {
        var services = new ServiceCollection();
        services.AddDbContextPool<ApplicationContext>(opts => opts.UseSqlServer(ConnectionString));
        using var provider = services.BuildServiceProvider();

        ApplicationContext first, second;
        using (var scope = provider.CreateScope())
            first = scope.ServiceProvider.GetRequiredService<ApplicationContext>();
        using (var scope = provider.CreateScope())
            second = scope.ServiceProvider.GetRequiredService<ApplicationContext>();

        Assert.Same(first, second);
    }

    private class ContextWithoutDbSet(DbContextOptions<ContextWithoutDbSet> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Student>();
    }

    private class NonGenericContext(DbContextOptions options) : DbContext(options);
}
