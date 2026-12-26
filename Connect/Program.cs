using Microsoft.Data.SqlClient;

try
{
    Console.WriteLine($"Microsoft.Data.SqlClient {typeof(SqlConnection).Assembly.GetName().Version}");
    Console.WriteLine($"Encrypt when the text does not name it: {new SqlConnectionStringBuilder("server=.").Encrypt}");

    var pipe = Environment.GetEnvironmentVariable("LOCALDB_PIPE");

    Try("no server on this machine", @"server=.; database=master; Integrated Security=true; Connect Timeout=5");
    Try("LocalDB by its name", @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True");
    Try("LocalDB by its name, Encrypt=False", @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;Encrypt=False");
    Try("the same instance as a plain server", $"server={pipe}; database=master; Integrated Security=true");
    Try("the same, TrustServerCertificate=True", $"server={pipe}; database=master; Integrated Security=true; TrustServerCertificate=True");
    Try("the same, Encrypt=False", $"server={pipe}; database=master; Integrated Security=true; Encrypt=False");
}
catch (Exception ex)
{
    Console.WriteLine(ex.Message);
}

static void Try(string name, string text)
{
    Console.WriteLine($"--- {name}");
    try
    {
        using var connection = new SqlConnection(text);
        connection.Open();
        using var command = new SqlCommand("SELECT encrypt_option FROM sys.dm_exec_connections WHERE session_id = @@SPID", connection);
        Console.WriteLine($"opened, encrypt_option = {command.ExecuteScalar()}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{ex.GetType().Name}: {ex.Message}");
    }
}
