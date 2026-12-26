using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EFCoreApp.Entities;

[Table("Student")]
public class Student
{
    [Column("StudentId")]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50, ErrorMessage = "Length must be at most 50 characters")]
    public string? Name { get; set; }

    public int? Age { get; set; }
    public bool IsRegularStudent { get; set; } = true;
}
