using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFCoreApp.Migrations;

/// <inheritdoc />
public partial class _20261226182447_OneToManyFluentAPI : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Evaluation",
            columns: table => new
            {
                EvaluationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Grade = table.Column<int>(type: "int", nullable: false),
                AdditionalExplanation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Evaluation", x => x.EvaluationId);
                table.ForeignKey(
                    name: "FK_Evaluation_Student_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Student",
                    principalColumn: "StudentId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Evaluation_StudentId",
            table: "Evaluation",
            column: "StudentId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Evaluation");
    }
}
