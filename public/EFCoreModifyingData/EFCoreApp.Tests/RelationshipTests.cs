using Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Tests;

public class RelationshipTests
{
    [Fact]
    public void WhenEveryChangeHasAMigration_ThenNoModelChangeIsPending()
    {
        using var context = SqlServerContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void WhenAClassIsReachedByANavigation_ThenItHasATableWithoutADbSet()
    {
        using var context = SqlServerContext();

        var tables = context.Model.GetEntityTypes().Select(e => e.GetTableName()!).Order();

        Assert.Equal(["Evaluation", "Student", "StudentDetails", "StudentSubject", "Subject"], tables);
    }

    [Theory]
    [InlineData(typeof(StudentDetails), true)]
    [InlineData(typeof(Evaluation), false)]
    public void WhenTheForeignKeyIsNotNullable_ThenTheRelationshipIsRequiredAndCascades(Type dependent, bool isUnique)
    {
        using var context = SqlServerContext();

        var foreignKey = Assert.Single(context.Model.FindEntityType(dependent)!.GetForeignKeys());

        Assert.True(foreignKey.IsRequired);
        Assert.Equal(isUnique, foreignKey.IsUnique);
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void WhenAJoinClassIsUsed_ThenItsKeyHoldsBothForeignKeys()
    {
        using var context = SqlServerContext();

        var joinClass = context.Model.FindEntityType(typeof(StudentSubject))!;

        Assert.Equal(["StudentId", "SubjectId"], joinClass.FindPrimaryKey()!.Properties.Select(p => p.Name));
        Assert.Equal(2, joinClass.GetForeignKeys().Count());
    }

    [Fact]
    public void WhenAStudentGetsSecondDetails_ThenTheUniqueIndexRefusesThem()
    {
        using var database = new TestDatabase<StudentContext>(options => new StudentContext(options));
        var id = database.SaveStudentWithEvaluation();
        using var context = database.NewContext();
        context.AddRange(new StudentDetails { StudentId = id }, new StudentDetails { StudentId = id });

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenAStudentIsDeleted_ThenTheEvaluationsGoToo(bool evaluationsAreLoaded)
    {
        using var database = new TestDatabase<StudentContext>(options => new StudentContext(options));
        database.SaveStudentWithEvaluation();

        database.DeleteTheStudent(evaluationsAreLoaded);

        using var context = database.NewContext();
        Assert.Empty(context.Set<Evaluation>());
    }

    // With Restrict the exception depends on who notices first: EF Core or the database.
    [Theory]
    [InlineData(true, typeof(InvalidOperationException))]
    [InlineData(false, typeof(DbUpdateException))]
    public void WhenDeleteIsRestricted_ThenAStudentWithAnEvaluationCannotBeDeleted(bool evaluationsAreLoaded, Type exception)
    {
        using var database = new TestDatabase<RestrictContext>(options => new RestrictContext(options));
        database.SaveStudentWithEvaluation();

        Assert.Throws(exception, () => database.DeleteTheStudent(evaluationsAreLoaded));

        using var context = database.NewContext();
        Assert.Single(context.Set<Student>());
        Assert.Single(context.Set<Evaluation>());
    }

    [Fact]
    public void WhenTheTwoClassesPointAtEachOther_ThenEFCoreMakesTheJoinTable_AndItCanBeSeeded()
    {
        using var database = new TestDatabase<DirectContext>(options => new DirectContext(options));
        using var context = database.NewContext();

        var reader = context.Set<Reader>().Include(r => r.Books).Single();

        Assert.Equal("BookReader", context.Model.FindEntityType("BookReader")!.GetTableName());
        Assert.Equal(DirectContext.BookId, Assert.Single(reader.Books).Id);
    }

    private static ApplicationContext SqlServerContext() => new(new DbContextOptionsBuilder<ApplicationContext>()
        .UseSqlServer("Server=not-used;Database=CodeMaze", options => options.MigrationsAssembly("EFCoreApp"))
        .Options);

    private class StudentContext(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
            => modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationContext).Assembly);
    }

    private class RestrictContext(DbContextOptions options) : StudentContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Student>().HasMany(e => e.Evaluations)
                .WithOne(s => s.Student)
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    private class Reader
    {
        public Guid Id { get; set; }
        public ICollection<Book> Books { get; set; } = [];
    }

    private class Book
    {
        public Guid Id { get; set; }
        public ICollection<Reader> Readers { get; set; } = [];
    }

    private class DirectContext(DbContextOptions options) : DbContext(options)
    {
        public static readonly Guid BookId = new("7e69e207-5131-4791-9064-57f6d3c47fc8");
        private static readonly Guid ReaderId = new("0a1f7c0e-52c1-4a55-9d57-2f1f4a3d9b11");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Reader>().HasData(new Reader { Id = ReaderId });
            modelBuilder.Entity<Book>().HasData(new Book { Id = BookId });
            modelBuilder.Entity<Reader>().HasMany(r => r.Books).WithMany(b => b.Readers)
                .UsingEntity(j => j.HasData(new { ReadersId = ReaderId, BooksId = BookId }));
        }
    }

    private sealed class TestDatabase<T> : IDisposable where T : DbContext
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");
        private readonly Func<DbContextOptions, T> _create;

        public TestDatabase(Func<DbContextOptions, T> create)
        {
            _create = create;
            _connection.Open();
            using var context = NewContext();
            context.Database.EnsureCreated();
        }

        public T NewContext() => _create(new DbContextOptionsBuilder<T>().UseSqlite(_connection).Options);

        // Leaves exactly one student, also in the part where the model brings rows of its own.
        public Guid SaveStudentWithEvaluation()
        {
            using var context = NewContext();
            context.RemoveRange(context.Set<Evaluation>());
            context.RemoveRange(context.Set<Student>());
            var student = new Student { Name = "New Student", Evaluations = { new Evaluation { Grade = 5 } } };
            context.Add(student);
            context.SaveChanges();

            return student.Id;
        }

        public void DeleteTheStudent(bool evaluationsAreLoaded)
        {
            using var context = NewContext();
            var students = context.Set<Student>();
            var student = evaluationsAreLoaded ? students.Include(s => s.Evaluations).Single() : students.Single();
            context.Remove(student);
            context.SaveChanges();
        }

        public void Dispose() => _connection.Dispose();
    }
}
