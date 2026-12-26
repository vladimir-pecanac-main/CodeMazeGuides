using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Entities;
using Microsoft.EntityFrameworkCore;

namespace EFCoreApp.Tests;

public class ModifyingDataTests : IDisposable
{
    private static readonly Guid John = new("660ed4cd-1361-4216-9faa-9636e4df681a");

    private readonly EFCoreAppFactory _factory = new();
    private readonly HttpClient _client;

    public ModifyingDataTests() => _client = _factory.CreateClient();

    [Fact]
    public async Task Post_SavesTheStudent_AndSaysWhereItIs()
    {
        var response = await Send(HttpMethod.Post, "/api/values", """{ "name": "New Student", "age": 22 }""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var student = (await response.Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.Equal($"http://localhost/api/Values/{student["id"]}", response.Headers.Location!.ToString());
        Assert.Equal("New Student", (string)(await GetJson(response.Headers.Location.ToString()))["name"]!);
        Assert.True((bool)student["isRegularStudent"]!);
    }

    [Theory]
    [InlineData("""{ "age": 22 }""", "The Name field is required.")]
    [InlineData("""{ "name": "123456789012345678901234567890123456789012345678901" }""", "Length must be at most 50 characters")]
    [InlineData("null", "A non-empty request body is required.")]
    public async Task Post_IsRefusedBeforeTheActionRuns_WhenTheBodyIsNotValid(string body, string message)
    {
        var response = await Send(HttpMethod.Post, "/api/values", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostRange_SavesAllStudents()
    {
        var response = await Send(HttpMethod.Post, "/api/values/postrange", """[{ "name": "Student 1" }, { "name": "Student 2" }]""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(5, _factory.InDatabase(c => c.Students.Count()));
    }

    [Fact]
    public async Task PostWithRelationship_SavesTheDetailsWithTheStudent()
    {
        var response = await Send(HttpMethod.Post, "/api/values/relationship", """{ "name": "New Student" }""");

        var student = (await response.Content.ReadFromJsonAsync<JsonNode>())!;
        var details = _factory.InDatabase(c => c.Set<StudentDetails>().Single());
        Assert.Equal("Added Address", details.Address);
        Assert.Equal((Guid)student["id"]!, details.StudentId);
    }

    [Fact]
    public async Task Put_ChangesTheStudent()
    {
        var response = await Send(HttpMethod.Put, $"/api/values/{John}", """{ "name": "John Doe updated", "age": 30 }""");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("John Doe updated", Load(John)!.Name);
    }

    [Theory]
    [InlineData("PUT", "/api/values/{0}")]
    [InlineData("PUT", "/api/values/{0}/relationship")]
    [InlineData("POST", "/api/values/{0}/relationship")]
    [InlineData("PUT", "/api/values/disconnected")]
    [InlineData("DELETE", "/api/values/{0}")]
    [InlineData("DELETE", "/api/values/{0}/soft")]
    [InlineData("DELETE", "/api/values/{0}/relationship")]
    [InlineData("GET", "/api/values/{0}")]
    public async Task WhenTheStudentDoesNotExist_ThenTheAnswerIsNotFound(string method, string url)
    {
        var id = Guid.NewGuid();

        var response = await Send(new HttpMethod(method), string.Format(url, id), $$"""{ "id": "{{id}}", "name": "Nobody" }""");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddRelationship_InsertsTheDetails_AndUpdateRelationship_ChangesThem()
    {
        var added = await Send(HttpMethod.Post, $"/api/values/{John}/relationship");
        var updated = await Send(HttpMethod.Put, $"/api/values/{John}/relationship", """{ "name": "John Doe", "age": 31 }""");

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        var student = Load(John)!;
        Assert.Equal(31, student.Age);
        Assert.Equal("added address", student.StudentDetails!.Address);
        Assert.Equal("Additional information updated", student.StudentDetails.AdditionalInformation);
    }

    [Fact]
    public async Task AddRelationship_ReplacesDetailsThatAreThereAlready()
    {
        await Send(HttpMethod.Post, $"/api/values/{John}/relationship");
        var first = _factory.InDatabase(c => c.Set<StudentDetails>().Single().Id);

        var response = await Send(HttpMethod.Post, $"/api/values/{John}/relationship");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.NotEqual(first, _factory.InDatabase(c => c.Set<StudentDetails>().Single().Id));
    }

    [Fact]
    public async Task UpdateDisconnected_ReadsTheAgeFromText_AndWritesTheWholeStudent()
    {
        var response = await Send(HttpMethod.Put, "/api/values/disconnected",
            $$"""{ "id": "{{John}}", "name": "Student updated 3", "age": "22", "isRegularStudent": false }""");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var student = Load(John)!;
        Assert.Equal(("Student updated 3", 22, false), (student.Name, student.Age, student.IsRegularStudent));
    }

    [Fact]
    public async Task UpdateDisconnected_DoesNotInsert_WhenTheIdIsMissing()
    {
        var response = await Send(HttpMethod.Put, "/api/values/disconnected", """{ "name": "Nobody" }""");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(3, _factory.InDatabase(c => c.Students.Count()));
    }

    [Fact]
    public async Task SoftDelete_HidesTheStudent_AndKeepsTheRow()
    {
        var response = await Send(HttpMethod.Delete, $"/api/values/{John}/soft");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2, (await GetJson("/api/values/without-deleted")).AsArray().Count);
        Assert.Equal(3, (await GetJson("/api/values/with-deleted")).AsArray().Count);
        Assert.True(_factory.InDatabase(c => c.Students.IgnoreQueryFilters().Single(s => s.Id == John).Deleted));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/values/{John}")).StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/values")]
    [InlineData("PUT", "/api/values/disconnected")]
    public async Task AClientCannotSetDeleted(string method, string url)
    {
        var id = method == "PUT" ? John : Guid.NewGuid();

        await Send(new HttpMethod(method), url, $$"""{ "id": "{{id}}", "name": "Sent by a client", "deleted": true }""");

        Assert.False(_factory.InDatabase(c => c.Students.IgnoreQueryFilters().Single(s => s.Id == id).Deleted));
    }

    [Theory]
    [InlineData("/api/values/{0}")]
    [InlineData("/api/values/{0}/relationship")]
    public async Task Delete_RemovesTheStudentAndEverythingThatBelongsToIt(string url)
    {
        await Send(HttpMethod.Post, $"/api/values/{John}/relationship");

        var response = await Send(HttpMethod.Delete, string.Format(url, John));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(Load(John));
        Assert.Empty(_factory.InDatabase(c => c.Set<StudentDetails>().ToList()));
        Assert.Empty(_factory.InDatabase(c => c.Set<Evaluation>().IgnoreQueryFilters().Where(e => e.StudentId == John).ToList()));
        Assert.Empty(_factory.InDatabase(c => c.Set<StudentSubject>().Where(s => s.StudentId == John).ToList()));
        Assert.Equal(4, _factory.InDatabase(c => c.Set<Subject>().Count()));
    }

    // The client may send more than the page shows: everything in the entity class is bound.
    [Fact]
    public async Task Post_AlsoSavesTheEvaluationsThatAClientSends()
    {
        await Send(HttpMethod.Post, "/api/values", """{ "name": "New Student", "evaluations": [{ "grade": 5 }] }""");

        Assert.Single(_factory.InDatabase(c => c.Students.Include(s => s.Evaluations).Single(s => s.Name == "New Student")).Evaluations);
    }

    private Student? Load(Guid id)
        => _factory.InDatabase(c => c.Students.IgnoreQueryFilters().Include(s => s.StudentDetails).SingleOrDefault(s => s.Id == id));

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, string? json = null)
        => _client.SendAsync(new HttpRequestMessage(method, url)
        {
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json")
        });

    private async Task<JsonNode> GetJson(string url) => (await _client.GetFromJsonAsync<JsonNode>(url))!;

    public void Dispose() => _factory.Dispose();
}
