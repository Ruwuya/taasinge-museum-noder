using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Mappings;

/// <summary>
/// Replaces the Access spellings in cleaned items with the names from the mapping files:
/// publishers, places and people. Values that are not in a file are kept as they are
/// and reported, so nothing is lost.
/// </summary>
public class NameNormaliser
{
    // Originals are matched exactly (after Text.Clean): "Wilh. Hansen" and "Wilhelm Hansen"
    // are different rows in the file, which is the point.
    private readonly Dictionary<string, string?> publishers;
    private readonly Dictionary<string, string?> places;
    private readonly Dictionary<string, List<PersonMappingRow>> people;
    private readonly List<Issue> issues;

    public NameNormaliser(
        IEnumerable<NameMappingRow> publisherRows,
        IEnumerable<NameMappingRow> placeRows,
        IEnumerable<PersonMappingRow> personRows,
        List<Issue> issues)
    {
        publishers = ToDictionary(publisherRows);
        places = ToDictionary(placeRows);
        people = personRows
            .Where(r => Text.Clean(r.Original) is not null)
            .GroupBy(r => Text.Clean(r.Original)!)
            .ToDictionary(g => g.Key, g => g.ToList());
        this.issues = issues;
    }

    public void Apply(ItemDraft item)
    {
        item.PublisherName = MapName(item, item.PublisherName, publishers, "publishers.csv");
        item.PlaceName = MapName(item, item.PlaceName, places, "places.csv");

        var mapped = new List<PersonDraft>();
        foreach (PersonDraft person in item.People)
        {
            mapped.AddRange(MapPerson(item, person));
        }

        item.People.Clear();
        item.People.AddRange(mapped);
    }

    private string? MapName(ItemDraft item, string? original, Dictionary<string, string?> map, string file)
    {
        if (original is null)
        {
            return null;
        }

        if (map.TryGetValue(original, out string? name))
        {
            return name; // null when the file says "store nothing"
        }

        AddIssue(item, file, original, $"Not in {file}; stored as it is");
        return original;
    }

    private IEnumerable<PersonDraft> MapPerson(ItemDraft item, PersonDraft person)
    {
        if (!people.TryGetValue(person.Name, out List<PersonMappingRow>? rows))
        {
            AddIssue(item, "people.csv", person.Name, "Not in people.csv; stored as one person");
            yield return person with { PlaceName = MapPlace(person.PlaceName) };
            yield break;
        }

        // One row per person. Rows without a name mean "not a person": skipped.
        foreach (PersonMappingRow row in rows)
        {
            if (Text.Clean(row.Name) is not { } name)
            {
                continue;
            }

            // The place from people.csv wins; otherwise the place the table gave (boeger's "sted").
            string? place = MapPlace(Text.Clean(row.Place) ?? person.PlaceName);

            yield return person with
            {
                Name = name,
                Kind = Text.Clean(row.Kind),
                PlaceName = place,
                Note = Text.Clean(row.Note),
            };
        }
    }

    // Same spelling rules as item places: Kjøbenhavn -> København. Unknown places are kept.
    private string? MapPlace(string? place) =>
        place is not null && places.TryGetValue(place, out string? mapped) ? mapped : place;

    private static Dictionary<string, string?> ToDictionary(IEnumerable<NameMappingRow> rows)
    {
        var map = new Dictionary<string, string?>();
        foreach (NameMappingRow row in rows)
        {
            if (Text.Clean(row.Original) is { } original)
            {
                map[original] = Text.Clean(row.Name);
            }
        }

        return map;
    }

    private void AddIssue(ItemDraft item, string column, string value, string problem) =>
        issues.Add(new Issue(item.SourceTable, item.SourceId, column, value, problem));
}
