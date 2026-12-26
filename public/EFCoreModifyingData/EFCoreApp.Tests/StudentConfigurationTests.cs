using System.ComponentModel.DataAnnotations;
using Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Tests;

public class StudentConfigurationTests
{
    [Fact]
    public void WhenTheModelIsConfigured_ThenTheTableHasTheseColumns()
    {
        using var context = new ApplicationContext(new DbContextOptionsBuilder<ApplicationContext>()
            .UseSqlServer("Server=not-used;Database=CodeMaze").Options);

        var script = context.Database.GenerateCreateScript().ReplaceLineEndings("\n");

        Assert.Contains(
            """
            CREATE TABLE [Student] (
                [StudentId] uniqueidentifier NOT NULL,
                [Name] nvarchar(50) NOT NULL,
                [Age] int NULL,
                [IsRegularStudent] bit NOT NULL DEFAULT CAST(1 AS bit),
                [Deleted] bit NOT NULL,
                CONSTRAINT [PK_Student] PRIMARY KEY ([StudentId])
            );
            """.ReplaceLineEndings("\n"), script);
    }

    [Fact]
    public void WhenNobodySetsIsRegularStudent_ThenTrueIsSaved()
    {
        using var database = new TestDatabase();

        database.Save(new Student { Name = "New Student" });

        Assert.True(database.LoadNewStudent().IsRegularStudent);
    }

    [Fact]
    public void WhenIsRegularStudentIsFalse_ThenFalseIsSaved()
    {
        using var database = new TestDatabase();

        database.Save(new Student { Name = "New Student", IsRegularStudent = false });

        Assert.False(database.LoadNewStudent().IsRegularStudent);
    }

    [Theory]
    [InlineData(null, "The Name field is required.")]
    [InlineData("123456789012345678901234567890123456789012345678901", "Length must be at most 50 characters")]
    public void WhenTheNameIsNotValid_ThenTheAttributeGivesItsMessage(string? name, string message)
    {
        var student = new Student { Name = name };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(student, new ValidationContext(student), results, validateAllProperties: true);

        Assert.Equal(message, Assert.Single(results).ErrorMessage);
    }

    private sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");
        private readonly DbContextOptions<ApplicationContext> _options;

        public TestDatabase()
        {
            _connection.Open();
            _options = new DbContextOptionsBuilder<ApplicationContext>().UseSqlite(_connection).Options;
            using var context = new ApplicationContext(_options);
            context.Database.EnsureCreated();
        }

        public void Save(Student student)
        {
            using var context = new ApplicationContext(_options);
            context.Add(student);
            context.SaveChanges();
        }

        public Student LoadNewStudent()
        {
            using var context = new ApplicationContext(_options);
            return context.Students.Single(s => s.Name == "New Student");
        }

        public void Dispose() => _connection.Dispose();
    }
}
