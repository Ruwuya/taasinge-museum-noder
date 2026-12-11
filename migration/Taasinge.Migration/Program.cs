using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Taasinge.Data.Models;

// ---------------------------------------------------------------
// 1. Which database? Must be given explicitly: --target test|prod
// ---------------------------------------------------------------
if (args.Length != 2 || args[0] != "--target" || (args[1] != "test" && args[1] != "prod"))
{
    Console.WriteLine("Usage: dotnet run -- --target test|prod");
    return 1;
}

string target = args[1];

// The migration empties the tables first, so production needs a confirmation.
if (target == "prod")
{
    Console.Write("This will DELETE ALL DATA in the production database. Type YES to continue: ");
    if (Console.ReadLine() != "YES")
    {
        Console.WriteLine("Cancelled.");
        return 1;
    }
}

// ---------------------------------------------------------------
// 2. Configuration: connection strings come from user-secrets
//    (local) or environment variables (other machines / server).
// ---------------------------------------------------------------
IConfiguration config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

// "test" -> ConnectionStrings:Test, "prod" -> ConnectionStrings:Prod
string connectionName = target == "test" ? "Test" : "Prod";
string? connectionString = config.GetConnectionString(connectionName);

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine($"No connection string 'ConnectionStrings:{connectionName}' found.");
    Console.WriteLine($"Set it with: dotnet user-secrets set \"ConnectionStrings:{connectionName}\" '<connection string>'");
    return 1;
}

// ---------------------------------------------------------------
// 3. Database context
// ---------------------------------------------------------------
DbContextOptions<TaasingeContext> options = new DbContextOptionsBuilder<TaasingeContext>()
    .UseMySQL(connectionString)
    .Options;

using var db = new TaasingeContext(options);

// ---------------------------------------------------------------
// 4. Connection test (temporary, replaced by the migration later)
// ---------------------------------------------------------------
if (!db.Database.CanConnect())
{
    Console.WriteLine($"Could not connect to the {target} database.");
    return 1;
}

Console.WriteLine($"Connected to the {target} database. item_type rows: {db.ItemTypes.Count()}");
return 0;
