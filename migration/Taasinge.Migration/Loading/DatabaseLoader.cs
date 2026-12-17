using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Taasinge.Data.Models;
using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Loading;

/// <summary>
/// Loads cleaned items into the database: empties the tables, then inserts lookups,
/// items, junctions, links and legacy records. Everything happens in one transaction:
/// if anything fails, the database is left exactly as it was.
/// </summary>
public class DatabaseLoader(TaasingeContext db, List<Issue> issues)
{
    /// <summary>
    /// Compares names the way the database does (collation utf8mb4_da_0900_ai_ci):
    /// ignoring case (ci) and accents (ai), with Danish rules ("aa" = "å").
    /// If C# thought two names were different but MySQL thought they were the same,
    /// the UNIQUE constraints on publisher.name, role.name etc. would fail.
    /// </summary>
    private static readonly StringComparer NameComparer = StringComparer.Create(
        new CultureInfo("da-DK"), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    // One entity per name, created the first time the name is seen and reused after that.
    private readonly Dictionary<string, ItemType> itemTypes = new(NameComparer);
    private readonly Dictionary<string, Publisher> publishers = new(NameComparer);
    private readonly Dictionary<string, Place> places = new(NameComparer);
    private readonly Dictionary<string, Location> locations = new(NameComparer);
    private readonly Dictionary<string, Role> roles = new(NameComparer);
    private readonly Dictionary<string, Person> people = new(NameComparer);
    private readonly Dictionary<string, Instrument> instruments = new(NameComparer);

    public void Load(IReadOnlyList<ItemDraft> drafts)
    {
        using var transaction = db.Database.BeginTransaction();

        EmptyTables();

        foreach (ItemDraft draft in drafts)
        {
            db.Items.Add(CreateItem(draft));
        }

        // One SaveChanges for everything: EF Core inserts in the right order
        // (lookups before items, items before junctions) and fills in the foreign keys.
        db.SaveChanges();

        transaction.Commit();
    }

    /// <summary>
    /// Deletes all rows, children before parents, so no foreign key is broken on the way.
    /// DELETE (not TRUNCATE): TRUNCATE commits the transaction in MySQL, so a failed load
    /// could not be rolled back.
    /// </summary>
    private void EmptyTables()
    {
        string[] statements =
        [
            "DELETE FROM legacy_record",
            "DELETE FROM item_link",
            "DELETE FROM item_person",
            "DELETE FROM item_instrument",
            "UPDATE item SET parent_item_id = NULL", // self-reference is RESTRICT
            "DELETE FROM item",
            "DELETE FROM person",
            "DELETE FROM publisher",
            "DELETE FROM item_type",
            "DELETE FROM role",
            "DELETE FROM instrument",
            "UPDATE location SET parent_location_id = NULL",
            "DELETE FROM location",
            "DELETE FROM place",
        ];

        foreach (string sql in statements)
        {
            db.Database.ExecuteSqlRaw(sql);
        }
    }

    private Item CreateItem(ItemDraft draft)
    {
        var item = new Item
        {
            ItemType = GetOrAdd(itemTypes, draft.ItemType, name => new ItemType { Name = name }),
            Title = draft.Title,
            Description = draft.Description,
            Remarks = draft.Remarks,
            WidthMm = draft.WidthMm,
            HeightMm = draft.HeightMm,
            ThicknessMm = draft.ThicknessMm,
            YearFrom = draft.YearFrom,
            YearTo = draft.YearTo,
            DateNote = draft.DateNote,
            Edition = draft.Edition,
            PageCount = draft.PageCount,
            SongCount = draft.SongCount,
            HasChordSymbols = draft.HasChordSymbols,
            Notation = draft.Notation,
            TocStatus = draft.TocStatus,
            CatalogueName = draft.CatalogueName,
            Publisher = draft.PublisherName is { } publisher
                ? GetOrAdd(publishers, publisher, name => new Publisher { Name = name })
                : null,
            PublicationPlace = GetPlace(draft.PlaceName),
            Location = GetLocation(draft),
        };

        foreach (LinkDraft link in draft.Links)
        {
            item.ItemLinks.Add(new ItemLink { Url = link.Url, Kind = link.Kind });
        }

        // item_person has the primary key (item, person, role): the same person in the
        // same role may only be added once per item.
        var added = new HashSet<(Person, Role)>();
        foreach (PersonDraft personDraft in draft.People)
        {
            Person person = GetPerson(draft, personDraft);
            Role role = GetOrAdd(roles, personDraft.Role, name => new Role { Name = name });

            if (added.Add((person, role)))
            {
                item.ItemPeople.Add(new ItemPerson { Person = person, Role = role });
            }
        }

        // item_instrument is a pure junction table (only the two keys), so EF Core maps it as a
        // many-to-many: adding to item.Instruments inserts the item_instrument row.
        foreach (string name in draft.Instruments.Distinct(NameComparer))
        {
            item.Instruments.Add(GetOrAdd(instruments, name, n => new Instrument { Name = n }));
        }

        item.LegacyRecords.Add(new LegacyRecord
        {
            SourceTable = draft.SourceTable,
            SourceId = draft.SourceId,
            RawRow = LegacyJson.Serialize(draft.RawRow),
        });

        return item;
    }

    /// <summary>
    /// The same name may exist in several places ("Kasse 1" in Lager and in another room),
    /// so a location inside another one is remembered by both names.
    /// </summary>
    private Location? GetLocation(ItemDraft draft)
    {
        if (draft.LocationName is not { } name)
        {
            return null;
        }

        Location? parent = draft.LocationParentName is { } parentName
            ? GetOrAdd(locations, parentName, n => new Location { Name = n })
            : null;

        string key = parent is null ? name : $"{parent.Name} > {name}";
        return GetOrAdd(locations, key, _ => new Location
        {
            Name = name,
            Kind = draft.LocationKind,
            ParentLocation = parent,
        });
    }

    private Place? GetPlace(string? name) =>
        name is null ? null : GetOrAdd(places, name, n => new Place { Name = n });

    /// <summary>
    /// People are matched by name: every row in people.csv with the same navn is one person.
    /// Kind, place and note are taken from the first row that has them; notes from several
    /// rows are combined. A different place on a later row is reported, not overwritten.
    /// </summary>
    private Person GetPerson(ItemDraft draft, PersonDraft personDraft)
    {
        if (!people.TryGetValue(personDraft.Name, out Person? person))
        {
            person = new Person { Name = personDraft.Name };
            people[personDraft.Name] = person;
        }

        person.Kind ??= personDraft.Kind;

        if (GetPlace(personDraft.PlaceName) is { } place)
        {
            if (person.Place is null)
            {
                person.Place = place;
            }
            else if (person.Place != place)
            {
                issues.Add(new Issue(draft.SourceTable, draft.SourceId, "people.csv", personDraft.Name,
                    $"Person has two places: kept \"{person.Place.Name}\", ignored \"{place.Name}\""));
            }
        }

        if (personDraft.Note is { } note &&
            !(person.Note ?? "").Split("; ").Contains(note, NameComparer))
        {
            person.Note = person.Note is null ? note : $"{person.Note}; {note}";
        }

        return person;
    }

    private static T GetOrAdd<T>(Dictionary<string, T> existing, string name, Func<string, T> create)
    {
        if (!existing.TryGetValue(name, out T? entity))
        {
            entity = create(name);
            existing[name] = entity;
        }

        return entity;
    }
}
