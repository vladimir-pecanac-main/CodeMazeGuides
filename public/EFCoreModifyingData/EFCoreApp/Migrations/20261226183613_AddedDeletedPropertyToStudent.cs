using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFCoreApp.Migrations;

/// <inheritdoc />
public partial class _20261226183613_AddedDeletedPropertyToStudent : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "Deleted",
            table: "Student",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.UpdateData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"),
            column: "Deleted",
            value: false);

        migrationBuilder.UpdateData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("4addc421-0937-45cb-b55c-200b45c6caca"),
            column: "Deleted",
            value: false);

        migrationBuilder.UpdateData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"),
            column: "Deleted",
            value: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Deleted",
            table: "Student");
    }
}
