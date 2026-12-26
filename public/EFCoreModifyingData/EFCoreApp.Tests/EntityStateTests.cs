using Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Tests;

// The values of State and IsModified that the article prints.
public class EntityStateTests : IDisposable
{
    private readonly EFCoreAppFactory _factory = new();

    [Fact]
    public void Add_GoesFromDetachedToAddedToUnchanged() => _factory.InDatabase(context =>
    {
        var student = new Student { Name = "New Student" };

        Assert.Equal(EntityState.Detached, context.Entry(student).State);
        context.Add(student);
        Assert.Equal(EntityState.Added, context.Entry(student).State);
        Assert.NotEqual(Guid.Empty, student.Id);
        Assert.Equal(1, context.SaveChanges());
        Assert.Equal(EntityState.Unchanged, context.Entry(student).State);

        return 0;
    });

    [Fact]
    public void AChangedProperty_MakesTheStudentModified_AndOnlyThatPropertyIsModified() => _factory.InDatabase(context =>
    {
        var student = context.Students.First(s => s.Name == "John Doe");
        Assert.Equal(EntityState.Unchanged, context.Entry(student).State);

        student.Name = "John Doe updated";
        student.Age = 30; // the value it already has

        Assert.Equal(EntityState.Modified, context.Entry(student).State);
        Assert.True(context.Entry(student).Property("Name").IsModified);
        Assert.False(context.Entry(student).Property("Age").IsModified);

        return 0;
    });

    [Fact]
    public void Attach_GivesUnchanged_AndUpdate_GivesModified() => _factory.InDatabase(context =>
    {
        var attached = new Student { Id = Guid.NewGuid(), Name = "Attached" };
        var updated = new Student { Id = Guid.NewGuid(), Name = "Updated" };

        context.Attach(attached);
        context.Update(updated);

        Assert.Equal(EntityState.Unchanged, context.Entry(attached).State);
        Assert.Equal(EntityState.Modified, context.Entry(updated).State);

        return 0;
    });

    [Fact]
    public void Update_WithAnEmptyId_GivesAdded() => _factory.InDatabase(context =>
    {
        var student = new Student { Name = "No id" };

        context.Update(student);

        Assert.Equal(EntityState.Added, context.Entry(student).State);

        return 0;
    });

    // The live code of the article: with an id of its own the new entity counts as one that exists already.
    [Fact]
    public void NewDetailsWithAnIdOfTheirOwn_AreTakenForAnExistingRow() => _factory.InDatabase(context =>
    {
        var student = context.Students.First(s => s.Name == "John Doe");
        student.StudentDetails = new StudentDetails { Id = new Guid("e2a3c45d-d19a-4603-b983-7f63e2b86f14") };

        Assert.Throws<DbUpdateConcurrencyException>(() => context.SaveChanges());

        return 0;
    });

    public void Dispose() => _factory.Dispose();
}
