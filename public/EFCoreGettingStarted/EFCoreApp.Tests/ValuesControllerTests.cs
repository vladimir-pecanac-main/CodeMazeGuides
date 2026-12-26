using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EFCoreApp.Tests;

// Get() only reads the model, so no database is needed and no connection is opened.
public class ValuesControllerTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task WhenGetIsCalled_ThenItReturnsTheTableTheKeyAndTheColumns()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/values");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"tableName":"Students","schemaName":null,"key":"PK_Students","columns":[""" +
            """{"name":"StudentId","type":"uniqueidentifier","isNullable":false},""" +
            """{"name":"Age","type":"int","isNullable":false},""" +
            """{"name":"Name","type":"nvarchar(max)","isNullable":true}]}""",
            await response.Content.ReadAsStringAsync());
    }
}
