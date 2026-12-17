using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>
/// Converts rows from the Access table "lager" into cleaned items. One row is a bag, folder
/// or bundle of music in one of the storage boxes 1-12, not a single book.
/// </summary>
public class LagerMapper(List<Issue> issues)
{
    public const string TableName = "lager";

    private readonly FieldCleaner clean = new(TableName, issues);

    public ItemDraft Map(LagerRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        var item = new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Nodesamling",
            Title = clean.Title(id, "udseende", row.Udseende),

            // Some texts start with a measure ("8 cm ..."). It is probably the thickness of the
            // bundle, but the table does not say so: kept as text until the museum confirms it.
            Description = Text.Clean(row.Indhold),

            // The text as written, e.g. "Salonorkester" or "Trompet m. fl.".
            Notation = Text.Clean(row.Instrument),

            // Box numbers are only unique inside the storage, so the box gets a parent.
            LocationName = Text.Clean(row.Kasse) is { } box ? $"Kasse {box}" : null,
            LocationKind = "box",
            LocationParentName = "Lager",
        };

        clean.Year(item, "årstal", row.Aarstal);

        item.Instruments.AddRange(InstrumentParser.Parse(row.Instrument, out List<string> unclear));
        foreach (string word in unclear)
        {
            clean.AddIssue(id, "instrument", item.Notation, $"\"{word}\" is unclear; not linked to an instrument");
        }

        // The column mixes players, owners, composers and places, so the role is the column name.
        FieldCleaner.Person(item, row.Musiker, "musiker");

        return item;
    }
}
