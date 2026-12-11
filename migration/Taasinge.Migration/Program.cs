using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Taasinge.Data.Models;
using CsvHelper;
using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;
using Taasinge.Migration.Sources;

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

// ---------------------------------------------------------------
// 5. Read Sangbøger.csv (made by export.sh). The path is relative to
//    the folder the program is run from: migration/Taasinge.Migration
// ---------------------------------------------------------------
string path = Path.Combine("..", "output", "csv", "Sangbøger.csv");
using var stream = File.OpenRead(path);
using var csv = CsvReader.Create(stream);
List<SangbogRow> records = csv.GetRecords<SangbogRow>().ToList();

Console.WriteLine($"Read {records.Count} rows from Sangbøger");

// ---------------------------------------------------------------
// 6. Clean: every row becomes an ItemDraft. Values that cannot be
//    cleaned automatically are collected in issues.
// ---------------------------------------------------------------
var issues = new List<Issue>();
var mapper = new SangbogMapper(issues);
List<ItemDraft> items = records.Select(mapper.Map).ToList();

Console.WriteLine($"Cleaned {items.Count} items, {issues.Count} values need checking:");
foreach (Issue issue in issues)
{
    Console.WriteLine($"  {issue.SourceTable} Id {issue.SourceId}, {issue.Column}: \"{issue.Value}\" - {issue.Problem}");
}

return 0;
