using System.Net;

namespace EFCoreApp.Tests;

// Get() reads the model. The tests replace SQL Server with SQLite, so the column types are the ones of SQLite.
public class ValuesControllerTests(EFCoreAppFactory factory)
    : IClassFixture<EFCoreAppFactory>
{
    [Fact]
    public async Task WhenGetIsCalled_ThenItReturnsTheTableTheKeyAndTheColumns()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/values");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"tableName":"Student","schemaName":null,"key":"PK_Student","columns":[""" +
            """{"name":"StudentId","type":"TEXT","isNullable":false},""" +
            """{"name":"Age","type":"INTEGER","isNullable":true},""" +
            """{"name":"IsRegularStudent","type":"INTEGER","isNullable":false},""" +
            """{"name":"Name","type":"TEXT","isNullable":false}]}""",
            await response.Content.ReadAsStringAsync());
    }
}
