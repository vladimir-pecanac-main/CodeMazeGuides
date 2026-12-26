using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Entities.Configuration;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Student");
        builder.Property(s => s.Age)
            .IsRequired(false);
        builder.Property(s => s.IsRegularStudent)
            .HasDefaultValue(true);

        builder.HasMany(e => e.Evaluations)
            .WithOne(s => s.Student)
            .HasForeignKey(s => s.StudentId);
    }
}
