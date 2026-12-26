using EFCoreApp.Entities;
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
        var entity = _context.Model
            .FindEntityType(typeof(Student))!;

        var tableName = entity.GetTableName();
        var schemaName = entity.GetSchema();
        var key = entity.FindPrimaryKey()?.GetName();
        var columns = entity.GetProperties()
            .Select(p => new { Name = p.GetColumnName(), Type = p.GetColumnType(), p.IsNullable });

        return Ok(new { tableName, schemaName, key, columns });
    }
}
