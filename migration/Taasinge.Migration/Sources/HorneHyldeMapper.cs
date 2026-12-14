using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>
/// Converts rows from the Access table "Horne-hylden" into cleaned items.
/// The table is named after the shelf the music stands on, so every item gets that shelf
/// as its location. It only has a title, the first piece and remarks.
/// </summary>
public class HorneHyldeMapper(List<Issue> issues)
{
    public const string TableName = "Horne-hylden";

    private readonly FieldCleaner clean = new(TableName, issues);

    public ItemDraft Map(HorneHyldeRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        return new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Nodebog",
            Title = clean.Title(id, "Bogtitel", row.Bogtitel),
            LocationName = "Horne-hylden",

            // The first piece in the book, e.g. "Carmen". Kept as text, so it is searchable.
            Description = Text.Clean(row.FoersteNummer) is { } first ? $"Første nummer: {first}" : null,

            // Remarks such as "L. J. Larsen" or "2/10-1921 Gerda Rasmussen, ..." are kept as
            // written: they may be owners or donors, but the table does not say which.
            Remarks = Text.Clean(row.Bemaerkninger),
        };
    }
}
