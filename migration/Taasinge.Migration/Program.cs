using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Taasinge.Data.Models;
using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;
using Taasinge.Migration.Loading;
using Taasinge.Migration.Mappings;
using Taasinge.Migration.Sources;

// Paths are relative to the folder the program is run from: migration/Taasinge.Migration
string csvFolder = Path.Combine("..", "output", "csv");      // made by export.sh
string mappingsFolder = Path.Combine("..", "mappings");
string publishersFile = Path.Combine(mappingsFolder, "publishers.csv");
string placesFile = Path.Combine(mappingsFolder, "places.csv");
string peopleFile = Path.Combine(mappingsFolder, "people.csv"); // git-ignored: private names

// ---------------------------------------------------------------
// 1. What to do:
//      --suggest-mappings    write draft mapping files (no database needed)
//      --target test|prod    migrate into that database
// ---------------------------------------------------------------
bool suggestMappings = args is ["--suggest-mappings"];
bool migrate = args is ["--target", "test" or "prod"];

if (!suggestMappings && !migrate)
{
    Console.WriteLine("Usage: dotnet run -- --target test|prod");
    Console.WriteLine("       dotnet run -- --suggest-mappings");
    return 1;
}

TaasingeContext? db = null;

if (migrate)
{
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

    // -----------------------------------------------------------
    // 2. Configuration: connection strings come from user-secrets
    //    (local) or environment variables (other machines / server).
    // -----------------------------------------------------------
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

    // -----------------------------------------------------------
    // 3. Database context + connection test
    // -----------------------------------------------------------
    DbContextOptions<TaasingeContext> options = new DbContextOptionsBuilder<TaasingeContext>()
        .UseMySQL(connectionString)
        .Options;

    db = new TaasingeContext(options);

    if (!db.Database.CanConnect())
    {
        Console.WriteLine($"Could not connect to the {target} database.");
        return 1;
    }

    Console.WriteLine($"Connected to the {target} database.");
}

// ---------------------------------------------------------------
// 4+5. Read every migrated Access table and clean it: every row
//      becomes an ItemDraft. Values that cannot be cleaned
//      automatically are collected in issues.
// ---------------------------------------------------------------
var issues = new List<Issue>();
List<ItemDraft> items = SourceFiles.ReadAll(csvFolder, issues);

Console.WriteLine($"Cleaned {items.Count} items");

// ---------------------------------------------------------------
// 6a. --suggest-mappings: write the draft mapping files and stop.
// ---------------------------------------------------------------
if (suggestMappings)
{
    List<PersonMappingRow> people = MappingFile.ReadPeople(peopleFile);
    int newPeople = MappingFile.AddMissing(
        people,
        MappingSuggester.SuggestPeople(
            items.SelectMany(i => i.People).Select(p => p.Name),
            people.Select(p => Text.Clean(p.Name)).OfType<string>()),
        r => r.Original);

    List<NameMappingRow> publishers = MappingFile.ReadNames(publishersFile);
    int newPublishers = MappingFile.AddMissing(
        publishers,
        MappingSuggester.SuggestNames(
            items.Select(i => i.PublisherName).OfType<string>(),
            publishers.Select(p => Text.Clean(p.Name)).OfType<string>()),
        r => r.Original);

    // Places: where items were published, and where people are from
    // (from the mapping file, or given by the table itself as in boeger's "sted").
    IEnumerable<string> placeValues = items.Select(i => i.PlaceName)
        .Concat(items.SelectMany(i => i.People).Select(p => p.PlaceName))
        .Concat(people.Select(p => Text.Clean(p.Place)))
        .OfType<string>();

    List<NameMappingRow> places = MappingFile.ReadNames(placesFile);
    int newPlaces = MappingFile.AddMissing(
        places,
        MappingSuggester.SuggestNames(placeValues, places.Select(p => Text.Clean(p.Name)).OfType<string>()),
        r => r.Original);

    MappingFile.WriteNames(publishersFile, publishers);
    MappingFile.WriteNames(placesFile, places);
    MappingFile.WritePeople(peopleFile, people);

    Console.WriteLine($"Added {newPublishers} new values to {publishersFile}");
    Console.WriteLine($"Added {newPlaces} new values to {placesFile}");
    Console.WriteLine($"Added {newPeople} new values to {peopleFile}");
    Console.WriteLine("Check the files and set tjekket to \"ja\" on the rows you have checked.");
    return 0;
}

// ---------------------------------------------------------------
// 6b. --target: replace Access spellings with the names from the
//     mapping files.
// ---------------------------------------------------------------
List<NameMappingRow> publisherRows = MappingFile.ReadNames(publishersFile);
List<NameMappingRow> placeRows = MappingFile.ReadNames(placesFile);
List<PersonMappingRow> personRows = MappingFile.ReadPeople(peopleFile);

var normaliser = new NameNormaliser(publisherRows, placeRows, personRows, issues);
foreach (ItemDraft item in items)
{
    normaliser.Apply(item);
}

PrintUnchecked(publishersFile, publisherRows.Count(r => r.Checked != MappingFile.Checked), publisherRows.Count);
PrintUnchecked(placesFile, placeRows.Count(r => r.Checked != MappingFile.Checked), placeRows.Count);
PrintUnchecked(peopleFile, personRows.Count(r => r.Checked != MappingFile.Checked), personRows.Count);

// ---------------------------------------------------------------
// 7. Load: empty the tables and insert everything, in one transaction.
// ---------------------------------------------------------------
try
{
    new DatabaseLoader(db!, issues).Load(items);
}
catch (Exception ex)
{
    // The transaction is rolled back: the database is unchanged.
    Console.WriteLine("Loading failed, nothing was changed in the database:");
    for (Exception? e = ex; e is not null; e = e.InnerException)
    {
        Console.WriteLine($"  {e.Message}");
    }
    return 1;
}

// Printed after loading, because the loader reports issues too (e.g. a person with two places).
Console.WriteLine($"{issues.Count} values need checking:");
foreach (Issue issue in issues)
{
    Console.WriteLine($"  {issue.SourceTable} Id {issue.SourceId}, {issue.Column}: \"{issue.Value}\" - {issue.Problem}");
}

Console.WriteLine("Loaded into the database:");
Console.WriteLine($"  item          {db!.Items.Count(),5}");
Console.WriteLine($"  item_person   {db.ItemPeople.Count(),5}");
Console.WriteLine($"  item_link     {db.ItemLinks.Count(),5}");
Console.WriteLine($"  item_instrument {db.Items.SelectMany(i => i.Instruments).Count(),3}");
Console.WriteLine($"  legacy_record {db.LegacyRecords.Count(),5}");
Console.WriteLine($"  person        {db.People.Count(),5}");
Console.WriteLine($"  publisher     {db.Publishers.Count(),5}");
Console.WriteLine($"  place         {db.Places.Count(),5}");
Console.WriteLine($"  location      {db.Locations.Count(),5}");
Console.WriteLine($"  role          {db.Roles.Count(),5}");
Console.WriteLine($"  item_type     {db.ItemTypes.Count(),5}");
Console.WriteLine($"  instrument    {db.Instruments.Count(),5}");

db.Dispose();
return 0;

static void PrintUnchecked(string file, int notChecked, int total) =>
    Console.WriteLine(total == 0
        ? $"{file}: missing - run with --suggest-mappings first"
        : $"{file}: {notChecked} of {total} rows not checked yet");
