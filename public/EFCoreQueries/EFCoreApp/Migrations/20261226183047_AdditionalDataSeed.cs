using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EFCoreApp.Migrations;

/// <inheritdoc />
public partial class _20261226183047_AdditionalDataSeed : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "Student",
            columns: new[] { "StudentId", "Age", "IsRegularStudent", "Name" },
            values: new object[,]
            {
                { new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"), 25, true, "Jane Doe" },
                { new Guid("4addc421-0937-45cb-b55c-200b45c6caca"), 28, true, "Mike Miles" },
                { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), 30, true, "John Doe" }
            });

        migrationBuilder.InsertData(
            table: "Subject",
            columns: new[] { "SubjectId", "SubjectName" },
            values: new object[,]
            {
                { new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8"), "Math" },
                { new Guid("89fc9e5d-74f6-4d2e-ae82-76f2b1decce7"), "English" },
                { new Guid("9e5f12c2-0aa2-49b0-9db2-7df40fecf9ad"), "History" },
                { new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f"), "Computer Science" }
            });

        migrationBuilder.InsertData(
            table: "Evaluation",
            columns: new[] { "EvaluationId", "AdditionalExplanation", "Grade", "StudentId" },
            values: new object[,]
            {
                { new Guid("0c78e3ee-6630-49be-805a-027d58717e08"), "Second test...", 4, new Guid("660ed4cd-1361-4216-9faa-9636e4df681a") },
                { new Guid("0c7d3dec-ca34-4a38-85c4-3658f3fa1c08"), "First test...", 3, new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac") },
                { new Guid("65c966d4-42e2-4055-8d79-bca655463244"), "Last test...", 2, new Guid("4addc421-0937-45cb-b55c-200b45c6caca") },
                { new Guid("f82eade0-2860-4130-8460-f7661a6dce34"), "First test...", 5, new Guid("660ed4cd-1361-4216-9faa-9636e4df681a") }
            });

        migrationBuilder.InsertData(
            table: "StudentSubject",
            columns: new[] { "StudentId", "SubjectId" },
            values: new object[,]
            {
                { new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"), new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8") },
                { new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"), new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f") },
                { new Guid("4addc421-0937-45cb-b55c-200b45c6caca"), new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f") },
                { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8") },
                { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("89fc9e5d-74f6-4d2e-ae82-76f2b1decce7") },
                { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("9e5f12c2-0aa2-49b0-9db2-7df40fecf9ad") }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Evaluation",
            keyColumn: "EvaluationId",
            keyValue: new Guid("0c78e3ee-6630-49be-805a-027d58717e08"));

        migrationBuilder.DeleteData(
            table: "Evaluation",
            keyColumn: "EvaluationId",
            keyValue: new Guid("0c7d3dec-ca34-4a38-85c4-3658f3fa1c08"));

        migrationBuilder.DeleteData(
            table: "Evaluation",
            keyColumn: "EvaluationId",
            keyValue: new Guid("65c966d4-42e2-4055-8d79-bca655463244"));

        migrationBuilder.DeleteData(
            table: "Evaluation",
            keyColumn: "EvaluationId",
            keyValue: new Guid("f82eade0-2860-4130-8460-f7661a6dce34"));

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"), new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8") });

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"), new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f") });

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("4addc421-0937-45cb-b55c-200b45c6caca"), new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f") });

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8") });

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("89fc9e5d-74f6-4d2e-ae82-76f2b1decce7") });

        migrationBuilder.DeleteData(
            table: "StudentSubject",
            keyColumns: new[] { "StudentId", "SubjectId" },
            keyValues: new object[] { new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"), new Guid("9e5f12c2-0aa2-49b0-9db2-7df40fecf9ad") });

        migrationBuilder.DeleteData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("410c14e3-e6df-45b8-8c6f-1e19aed675ac"));

        migrationBuilder.DeleteData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("4addc421-0937-45cb-b55c-200b45c6caca"));

        migrationBuilder.DeleteData(
            table: "Student",
            keyColumn: "StudentId",
            keyValue: new Guid("660ed4cd-1361-4216-9faa-9636e4df681a"));

        migrationBuilder.DeleteData(
            table: "Subject",
            keyColumn: "SubjectId",
            keyValue: new Guid("7e69e207-5131-4791-9064-57f6d3c47fc8"));

        migrationBuilder.DeleteData(
            table: "Subject",
            keyColumn: "SubjectId",
            keyValue: new Guid("89fc9e5d-74f6-4d2e-ae82-76f2b1decce7"));

        migrationBuilder.DeleteData(
            table: "Subject",
            keyColumn: "SubjectId",
            keyValue: new Guid("9e5f12c2-0aa2-49b0-9db2-7df40fecf9ad"));

        migrationBuilder.DeleteData(
            table: "Subject",
            keyColumn: "SubjectId",
            keyValue: new Guid("fee204f4-a51d-44bb-a3d7-dcc2b5ee5d4f"));
    }
}
