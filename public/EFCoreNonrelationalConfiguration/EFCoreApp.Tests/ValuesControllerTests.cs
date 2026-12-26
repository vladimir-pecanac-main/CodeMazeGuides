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
            """{"tableName":"Student","schemaName":null,"key":"PK_Student","columns":[""" +
            """{"name":"StudentId","type":"uniqueidentifier","isNullable":false},""" +
            """{"name":"Age","type":"int","isNullable":true},""" +
            """{"name":"IsRegularStudent","type":"bit","isNullable":false},""" +
            """{"name":"Name","type":"nvarchar(50)","isNullable":false}]}""",
            await response.Content.ReadAsStringAsync());
    }
}
