using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Entities;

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

    [JsonIgnore]
    public bool Deleted { get; set; }

    public StudentDetails? StudentDetails { get; set; }

    public ICollection<Evaluation> Evaluations { get; set; } = [];

    public ICollection<StudentSubject> StudentSubjects { get; set; } = [];
}
