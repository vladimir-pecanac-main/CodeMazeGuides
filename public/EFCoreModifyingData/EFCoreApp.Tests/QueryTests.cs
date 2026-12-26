using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Tests;

// Every query of the controller, against the seeded rows.
public class QueryTests : IDisposable
{
    private readonly EFCoreAppFactory _factory = new();
    private readonly HttpClient _client;

    public QueryTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Get_ReturnsTheStudentsOver25_WithoutTheirRelatedData()
    {
        var students = (await GetJson("/api/values")).AsArray();

        Assert.Equal(["John Doe", "Mike Miles"], students.Select(s => (string)s!["name"]!).Order());
        Assert.All(students, s =>
        {
            Assert.Null(s!["studentDetails"]);
            Assert.Empty(s["evaluations"]!.AsArray());
            Assert.Empty(s["studentSubjects"]!.AsArray());
        });
    }

    [Fact]
    public async Task Include_LoadsTheEvaluations_AndLeavesTheSubjectsOut()
    {
        var student = await GetJson("/api/values/include");

        Assert.Equal("Jane Doe", (string)student["name"]!);
        var evaluation = Assert.Single(student["evaluations"]!.AsArray())!;
        Assert.Equal(3, (int)evaluation["grade"]!);
        Assert.Null(evaluation["student"]);
        Assert.Empty(student["studentSubjects"]!.AsArray());
    }

    [Theory]
    [InlineData("/api/values/then-include")]
    [InlineData("/api/values/explicit-loading")]
    public async Task ThenIncludeAndExplicitLoading_GiveTheSameStudentWithTheSubjects(string url)
    {
        var student = await GetJson(url);

        Assert.Equal("Jane Doe", (string)student["name"]!);
        Assert.Single(student["evaluations"]!.AsArray());
        Assert.Equal(["Computer Science", "Math"],
            student["studentSubjects"]!.AsArray().Select(s => (string)s!["subject"]!["subjectName"]!).Order());
    }

    [Fact]
    public async Task ExplicitLoadingWithQuery_CountsAndReadsWithoutLoadingTheEvaluations()
        => Assert.Equal("""{"evaluationsCount":1,"gradesPerStudent":[3]}""", (await GetJson("/api/values/explicit-loading-query")).ToJsonString());

    [Fact]
    public async Task Select_ReturnsOnlyThePropertiesWeAskFor()
    {
        var students = (await GetJson("/api/values/select")).AsArray();

        Assert.Equal(
            [
                """{"name":"Jane Doe","age":25,"numberOfEvaluations":1}""",
                """{"name":"John Doe","age":30,"numberOfEvaluations":2}""",
                """{"name":"Mike Miles","age":28,"numberOfEvaluations":1}"""
            ],
            students.Select(s => s!.ToJsonString()).Order());
    }

    [Fact]
    public async Task ClientEvaluation_JoinsTheExplanationsIntoOneString()
    {
        var student = await GetJson("/api/values/client-evaluation");

        Assert.Equal(["First test...", "Second test..."], ((string)student["explanations"]!).Split(',').Order());
    }

    [Fact]
    public async Task FromSqlRaw_FindsTheStudent_AndIncludeCanBeAdded()
    {
        var student = await GetJson("/api/values/from-sql");
        var withEvaluations = await GetJson("/api/values/from-sql-include");

        Assert.Equal("John Doe", (string)student["name"]!);
        Assert.Empty(student["evaluations"]!.AsArray());
        Assert.Equal(2, withEvaluations["evaluations"]!.AsArray().Count);
    }

    [Fact]
    public async Task ExecuteSqlRaw_ReturnsTheNumberOfRows_AndChangesTheRow()
    {
        var response = await _client.PutAsync("/api/values/execute-sql", null);

        Assert.Equal("""{"rowsAffected":1}""", await response.Content.ReadAsStringAsync());
        Assert.Equal(29, _factory.InDatabase(c => c.Students.Single(s => s.Name == "Mike Miles").Age));
    }

    [Fact]
    public async Task Reload_BringsTheNewValueIntoTheLoadedStudent()
    {
        await _client.PutAsync("/api/values/execute-sql", null);

        var response = await _client.PutAsync("/api/values/reload", null);

        Assert.Equal("""{"rowsAffected":1,"ageBeforeReload":29,"ageAfterReload":28}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task WhenThereAreNoStudents_ThenExplicitLoadingAnswersNotFound()
    {
        _factory.InDatabase(c => c.Students.ExecuteDelete());

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/values/explicit-loading")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/values/explicit-loading-query")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsync("/api/values/reload", null)).StatusCode);
    }

    [Fact]
    public void WhenARelatedRowIsMissing_ThenIncludeDoesNotFail()
    {
        var student = _factory.InDatabase(c => c.Students.Include(s => s.StudentDetails).First(s => s.Name == "Jane Doe"));

        Assert.Null(student.StudentDetails);
    }

    [Fact]
    public void WhenAMethodOfOurOwnIsInTheLastSelect_ThenItRuns_ButInWhereItIsAnError()
    {
        var names = _factory.InDatabase(c => c.Students.OrderBy(s => s.Name).Select(s => Shorten(s.Name)).ToList());

        Assert.Equal(["Jane", "John", "Mike"], names);
        var exception = Assert.Throws<InvalidOperationException>(
            () => _factory.InDatabase(c => c.Students.Where(s => Shorten(s.Name) == "Jane").ToList()));
        Assert.Contains("could not be translated", exception.Message);
    }

    // The value closes the text of the SQL and adds a condition that is always true.
    [Fact]
    public void WhenTheValueHoldsAQuote_ThenOnlyInterpolationInFromSqlRawChangesTheQuery()
    {
        var name = "x' OR 'a' = 'a";

        Assert.Empty(_factory.InDatabase(c => c.Students.FromSqlRaw("SELECT * FROM Student WHERE Name = {0}", name).ToList()));
        Assert.Empty(_factory.InDatabase(c => c.Students.FromSql($"SELECT * FROM Student WHERE Name = {name}").ToList()));
#pragma warning disable EF1002 // the test shows what the warning is about
        Assert.Equal(3, _factory.InDatabase(c => c.Students.FromSqlRaw($"SELECT * FROM Student WHERE Name = '{name}'").ToList()).Count);
#pragma warning restore EF1002
    }

    // The procedure itself needs SQL Server. A query that is built on top of it fails before anything is sent.
    [Fact]
    public void WhenAProcedureCallIsComposed_ThenItIsAnError()
    {
        using var context = new ApplicationContext(new DbContextOptionsBuilder<ApplicationContext>()
            .UseSqlServer("Server=not-used;Database=CodeMaze").Options);
        var call = context.Students.FromSqlRaw("EXECUTE dbo.MyCustomProcedure");

        // The query filter of Student counts as a query on top as well.
        Assert.Throws<InvalidOperationException>(() => call.ToQueryString());
        Assert.Equal("EXECUTE dbo.MyCustomProcedure", call.IgnoreQueryFilters().ToQueryString().TrimEnd());
        Assert.Throws<InvalidOperationException>(() => call.IgnoreQueryFilters().Include(s => s.Evaluations).ToQueryString());
    }

    private static string Shorten(string? name) => name!.Split(' ')[0];

    private async Task<JsonNode> GetJson(string url) => (await _client.GetFromJsonAsync<JsonNode>(url))!;

    public void Dispose() => _factory.Dispose();
}
