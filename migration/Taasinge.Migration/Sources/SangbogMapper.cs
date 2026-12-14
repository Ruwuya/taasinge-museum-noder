using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>Converts rows from the Access table "Sangbøger" into cleaned items.</summary>
public class SangbogMapper(List<Issue> issues)
{
    public const string TableName = "Sangbøger";

    private readonly FieldCleaner clean = new(TableName, issues);

    public ItemDraft Map(SangbogRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        var item = new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Sangbog",
            Title = clean.Title(id, "Bogtitel", row.Bogtitel),

            // Plain text columns: only cleaned.
            Edition = Text.Clean(row.Udgave),
            Remarks = Text.Clean(row.Bemaerkninger),
            Description = Text.Clean(row.AndetIndhold),

            // Lookups: kept as names. Spelling variants are merged by NameNormaliser.
            PublisherName = Text.Clean(row.ForlagTrykkeri),
            PlaceName = Text.Clean(row.By),
            LocationName = Text.Clean(row.Placering) is { } placering ? Capitalise(placering) : null,
        };

        clean.Size(item, "Størrelse", row.Stoerrelse);
        clean.Year(item, "Årstal", row.Aarstal);
        item.PageCount = clean.Count(item, "Antal sider", row.AntalSider);
        item.SongCount = clean.Count(item, "Antal sange", row.AntalSange);
        clean.ChordSymbols(item, "becifringer", row.Becifringer);
        clean.Toc(item, "Indholdsfortegnelse", row.Indholdsfortegnelse);

        if (Text.Clean(row.Noder) is { } noder)
        {
            item.Notation = ValueMaps.NormaliseNotation(noder);
        }

        FieldCleaner.Person(item, row.Udgivere, "udgiver");
        FieldCleaner.Person(item, row.Ved, "ved");
        FieldCleaner.Person(item, row.Donator, "donor");

        return item;
    }

    // "bunke" -> "Bunke"
    private static string Capitalise(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
