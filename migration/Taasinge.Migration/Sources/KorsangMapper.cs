using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>
/// Converts rows from the Access table "korsange" (choir music) into cleaned items.
/// The columns are the same as in "Sangbøger", plus "stemmer" (voice parts).
/// </summary>
public class KorsangMapper(List<Issue> issues)
{
    public const string TableName = "korsange";

    private readonly FieldCleaner clean = new(TableName, issues);

    public ItemDraft Map(KorsangRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        var item = new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Korsang",
            Title = clean.Title(id, "Bogtitel", row.Bogtitel),

            Edition = Text.Clean(row.Udgave),
            Remarks = Text.Clean(row.Bemaerkninger),
            Description = Text.Clean(row.AndetIndhold),

            PublisherName = Text.Clean(row.ForlagTrykkeri),
            PlaceName = Text.Clean(row.By),

            // The voice text as written, e.g. "Tenor 1 + 2 og Bas 1 + 2" or "4 st. kor".
            Notation = Text.Clean(row.Stemmer),
        };

        clean.Size(item, "Størrelse", row.Stoerrelse);
        clean.Year(item, "Årstal", row.Aarstal);
        item.PageCount = clean.Count(item, "Antal sider", row.AntalSider);
        item.SongCount = clean.Count(item, "Antal sange", row.AntalSange);

        // The voices it names become item_instrument rows, so you can search for e.g. "Tenor".
        item.Instruments.AddRange(VoiceParser.Parse(row.Stemmer));

        FieldCleaner.Person(item, row.Udgivere, "udgiver");
        FieldCleaner.Person(item, row.Ved, "ved");
        FieldCleaner.Person(item, row.Donator, "donor");

        return item;
    }
}
