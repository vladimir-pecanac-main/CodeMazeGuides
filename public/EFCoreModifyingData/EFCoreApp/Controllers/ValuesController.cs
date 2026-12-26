using Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ValuesController : ControllerBase
{
    private readonly ApplicationContext _context;

    public ValuesController(ApplicationContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var students = _context.Students
            .AsNoTracking()
            .Where(s => s.Age > 25)
            .ToList();

        return Ok(students);
    }

    [HttpGet("include")]
    public IActionResult GetWithInclude()
    {
        var student = _context.Students
            .Include(e => e.Evaluations)
            .OrderBy(s => s.Name)
            .FirstOrDefault();

        return Ok(student);
    }

    [HttpGet("then-include")]
    public IActionResult GetWithThenInclude()
    {
        var student = _context.Students
            .Include(e => e.Evaluations)
            .Include(ss => ss.StudentSubjects)
            .ThenInclude(s => s.Subject)
            .OrderBy(s => s.Name)
            .FirstOrDefault();

        return Ok(student);
    }

    [HttpGet("explicit-loading")]
    public IActionResult GetWithExplicitLoading()
    {
        var student = _context.Students
            .OrderBy(s => s.Name)
            .FirstOrDefault();

        if (student is null)
            return NotFound();

        _context.Entry(student)
            .Collection(e => e.Evaluations)
            .Load();

        _context.Entry(student)
            .Collection(ss => ss.StudentSubjects)
            .Load();

        foreach (var studentSubject in student.StudentSubjects)
        {
            _context.Entry(studentSubject)
                .Reference(s => s.Subject)
                .Load();
        }

        return Ok(student);
    }

    [HttpGet("explicit-loading-query")]
    public IActionResult GetWithExplicitLoadingQuery()
    {
        var student = _context.Students
            .OrderBy(s => s.Name)
            .FirstOrDefault();

        if (student is null)
            return NotFound();

        var evaluationsCount = _context.Entry(student)
            .Collection(e => e.Evaluations)
            .Query()
            .Count();

        var gradesPerStudent = _context.Entry(student)
            .Collection(e => e.Evaluations)
            .Query()
            .Select(e => e.Grade)
            .ToList();

        return Ok(new { evaluationsCount, gradesPerStudent });
    }

    [HttpGet("select")]
    public IActionResult GetWithSelect()
    {
        var students = _context.Students
            .Select(s => new
            {
                s.Name,
                s.Age,
                NumberOfEvaluations = s.Evaluations.Count
            })
            .ToList();

        return Ok(students);
    }

    [HttpGet("client-evaluation")]
    public IActionResult GetWithClientEvaluation()
    {
        var student = _context.Students
            .Where(s => s.Name == "John Doe")
            .Select(s => new
            {
                s.Name,
                s.Age,
                Explanations = string.Join(",", s.Evaluations
                    .Select(e => e.AdditionalExplanation))
            })
            .FirstOrDefault();

        return Ok(student);
    }

    [HttpGet("from-sql")]
    public IActionResult GetWithFromSqlRaw()
    {
        var student = _context.Students
            .FromSqlRaw("SELECT * FROM Student WHERE Name = {0}", "John Doe")
            .OrderBy(s => s.Id)
            .FirstOrDefault();

        return Ok(student);
    }

    [HttpGet("procedure")]
    public IActionResult GetWithProcedure()
    {
        var students = _context.Students
            .FromSqlRaw("EXECUTE dbo.MyCustomProcedure")
            .IgnoreQueryFilters()
            .ToList();

        return Ok(students);
    }

    [HttpGet("from-sql-include")]
    public IActionResult GetWithFromSqlRawAndInclude()
    {
        var student = _context.Students
            .FromSqlRaw("SELECT * FROM Student WHERE Name = {0}", "John Doe")
            .Include(e => e.Evaluations)
            .OrderBy(s => s.Id)
            .FirstOrDefault();

        return Ok(student);
    }

    [HttpPut("execute-sql")]
    public IActionResult UpdateWithExecuteSqlRaw()
    {
        var rowsAffected = _context.Database
            .ExecuteSqlRaw(
                @"UPDATE Student
                  SET Age = {0}
                  WHERE Name = {1}", 29, "Mike Miles");

        return Ok(new { RowsAffected = rowsAffected });
    }

    [HttpPut("reload")]
    public IActionResult UpdateWithReload()
    {
        var studentForUpdate = _context.Students
            .FirstOrDefault(s => s.Name == "Mike Miles");

        if (studentForUpdate is null)
            return NotFound();

        var age = 28;

        var rowsAffected = _context.Database
            .ExecuteSqlRaw(@"UPDATE Student
                             SET Age = {0}
                             WHERE Name = {1}", age, studentForUpdate.Name!);

        var ageBeforeReload = studentForUpdate.Age;

        _context.Entry(studentForUpdate).Reload();

        var ageAfterReload = studentForUpdate.Age;

        return Ok(new { RowsAffected = rowsAffected, ageBeforeReload, ageAfterReload });
    }

    [HttpGet("{id}")]
    public IActionResult GetById(Guid id)
    {
        var student = _context.Students
            .AsNoTracking()
            .Include(s => s.StudentDetails)
            .FirstOrDefault(s => s.Id == id);

        if (student is null)
            return NotFound();

        return Ok(student);
    }

    [HttpPost]
    public IActionResult Post([FromBody] Student student)
    {
        _context.Add(student);
        _context.SaveChanges();

        return CreatedAtAction(nameof(GetById), new { id = student.Id }, student);
    }

    [HttpPost("postrange")]
    public IActionResult PostRange([FromBody] IEnumerable<Student> students)
    {
        _context.AddRange(students);
        _context.SaveChanges();

        return CreatedAtAction(nameof(Get), students);
    }

    [HttpPost("relationship")]
    public IActionResult PostWithRelationship([FromBody] Student student)
    {
        student.StudentDetails = new StudentDetails
        {
            Address = "Added Address",
            AdditionalInformation = "Additional information added"
        };

        _context.Add(student);
        _context.SaveChanges();

        return CreatedAtAction(nameof(GetById), new { id = student.Id }, student);
    }

    [HttpPut("{id}")]
    public IActionResult Put(Guid id, [FromBody] Student student)
    {
        var dbStudent = _context.Students
            .FirstOrDefault(s => s.Id == id);

        if (dbStudent is null)
            return NotFound();

        dbStudent.Age = student.Age;
        dbStudent.Name = student.Name;
        dbStudent.IsRegularStudent = student.IsRegularStudent;

        _context.SaveChanges();

        return NoContent();
    }

    [HttpPut("{id}/relationship")]
    public IActionResult UpdateRelationship(Guid id, [FromBody] Student student)
    {
        var dbStudent = _context.Students
            .Include(s => s.StudentDetails)
            .FirstOrDefault(s => s.Id == id);

        if (dbStudent?.StudentDetails is null)
            return NotFound();

        dbStudent.Age = student.Age;
        dbStudent.Name = student.Name;
        dbStudent.IsRegularStudent = student.IsRegularStudent;
        dbStudent.StudentDetails.AdditionalInformation = "Additional information updated";

        _context.SaveChanges();

        return NoContent();
    }

    [HttpPost("{id}/relationship")]
    public IActionResult AddRelationship(Guid id)
    {
        var dbStudent = _context.Students
            .Include(s => s.StudentDetails)
            .FirstOrDefault(s => s.Id == id);

        if (dbStudent is null)
            return NotFound();

        dbStudent.StudentDetails = new StudentDetails
        {
            Address = "added address",
            AdditionalInformation = "Additional information for student 2"
        };

        _context.SaveChanges();

        return NoContent();
    }

    [HttpPut("disconnected")]
    public IActionResult UpdateDisconnected([FromBody] Student student)
    {
        if (!_context.Students.Any(s => s.Id == student.Id))
            return NotFound();

        _context.Update(student);
        _context.SaveChanges();

        return NoContent();
    }

    [HttpDelete("{id}/soft")]
    public IActionResult SoftDelete(Guid id)
    {
        var student = _context.Students
            .FirstOrDefault(s => s.Id == id);

        if (student is null)
            return NotFound();

        student.Deleted = true;
        _context.SaveChanges();

        return NoContent();
    }

    [HttpGet("without-deleted")]
    public IActionResult GetWithoutDeleted()
    {
        var studentsWithoutDeleted = _context.Students.ToList();

        return Ok(studentsWithoutDeleted);
    }

    [HttpGet("with-deleted")]
    public IActionResult GetWithDeleted()
    {
        var studentsWithDeleted = _context.Students
            .IgnoreQueryFilters()
            .ToList();

        return Ok(studentsWithDeleted);
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(Guid id)
    {
        var student = _context.Students
            .FirstOrDefault(s => s.Id == id);

        if (student is null)
            return NotFound();

        _context.Remove(student);
        _context.SaveChanges();

        return NoContent();
    }

    [HttpDelete("{id}/relationship")]
    public IActionResult DeleteRelationships(Guid id)
    {
        var student = _context.Students
            .Include(s => s.StudentDetails)
            .FirstOrDefault(s => s.Id == id);

        if (student is null)
            return NotFound();

        _context.Remove(student);
        _context.SaveChanges();

        return NoContent();
    }
}
