using EFCoreApp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EFCoreApp.Tests;

// The options name a server that does not exist: every test here reads the model only.
public class ApplicationContextTests
{
    private const string ConnectionString = "Server=not-used;Database=CodeMaze";

    [Fact]
    public void WhenAClassHasNoTableAttribute_ThenTheTableHasTheNameOfTheDbSetProperty()
    {
        using var context = new CourseContext(
            new DbContextOptionsBuilder<CourseContext>().UseSqlServer(ConnectionString).Options);

        var course = context.Model.FindEntityType(typeof(Course))!;

        Assert.Equal("Courses", course.GetTableName());
        Assert.Equal("PK_Courses", course.FindPrimaryKey()!.GetName());
    }

    [Fact]
    public void WhenTheContextHasNoDbSetProperty_ThenTheTableHasTheNameOfTheClass()
    {
        using var context = new ContextWithoutDbSet(
            new DbContextOptionsBuilder<ContextWithoutDbSet>().UseSqlServer(ConnectionString).Options);

        Assert.Equal("Course", context.Model.FindEntityType(typeof(Course))!.GetTableName());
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
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Course>();
    }

    private class CourseContext(DbContextOptions<CourseContext> options) : DbContext(options)
    {
        public DbSet<Course> Courses { get; set; }
    }

    private class Course
    {
        public Guid CourseId { get; set; }
    }

    private class NonGenericContext(DbContextOptions options) : DbContext(options);
}
