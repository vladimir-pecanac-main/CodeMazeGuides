using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

try
{
    var name = "x' OR 'a' = 'a";
    Console.WriteLine($"value: {name}");

    Show("FromSqlRaw with {0}", c => c.Students.FromSqlRaw("SELECT * FROM Student WHERE Name = {0}", name));
    Show("FromSql with interpolation", c => c.Students.FromSql($"SELECT * FROM Student WHERE Name = {name}"));
    Show("FromSqlRaw with interpolation", c => c.Students.FromSqlRaw($"SELECT * FROM Student WHERE Name = '{name}'"));
}
catch (Exception ex)
{
    Console.WriteLine($"{ex.GetType().Name}: {ex.Message}");
}

static void Show(string title, Func<ApplicationContext, IQueryable<Student>> query)
{
    // Sensitive data logging prints the parameter values. For this probe only.
    using var context = new ApplicationContext(new DbContextOptionsBuilder<ApplicationContext>()
        .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=CodeMaze;Trusted_Connection=True")
        .EnableSensitiveDataLogging()
        .LogTo(Console.WriteLine, [RelationalEventId.CommandExecuted], options: DbContextLoggerOptions.None)
        .Options);

    Console.WriteLine($"--- {title}");
    var students = query(context).ToList();
    Console.WriteLine($"rows: {students.Count} {string.Join(", ", students.Select(s => s.Name))}");
}
