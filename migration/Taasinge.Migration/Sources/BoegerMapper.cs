using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>
/// Converts rows from the Access table "boeger" (music books) into cleaned items.
///
/// The columns mean:
///   forfatter = composer/author     -> role "forfatter"
///   fra       = where it came from  -> role "donor" (same as Donator in the other tables)
///   person    = a name in the book: an earlier owner, a dedication or a music shop's stamp
///                                    -> role "ejer"
///   sted      = a place, but of two different kinds (see PlaceOfSted)
/// </summary>
public class BoegerMapper(List<Issue> issues)
{
    public const string TableName = "boeger";

    private readonly FieldCleaner clean = new(TableName, issues);

    /// <summary>
    /// Places where music publishers were. When "sted" is one of these, it is where the book
    /// was published. Any other place (Hundstrup, Kirkeby, Odense...) is where the owner or
    /// donor lived: e.g. the London publisher Augener's books say "sted: Hundstrup".
    /// </summary>
    private static readonly HashSet<string> PublishingPlaces = new(StringComparer.OrdinalIgnoreCase)
    {
        "København", "Kjøbenhavn", "Leipzig", "London", "Stockholm", "Stockholm/Helsingfors",
        "Helsingfors", "Hamborg", "Aarhus", "Kristiania, Norge", "Tyskland", "Sverige", "Finland",
        "England", "Maiami, Flodisa, USA",
    };

    public ItemDraft Map(BoegerRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        var item = new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Nodebog",
            Title = clean.Title(id, "Bogtitel", row.Bogtitel),
            PublisherName = Text.Clean(row.ForlagTrykkeri),
        };

        clean.Year(item, "udgivet", row.Udgivet);
        Remarks(item, row.Bemaerkninger);

        string? sted = Text.Clean(row.Sted);
        string? person = Text.Clean(row.Person);
        string? fra = Text.Clean(row.Fra);

        // sted belongs to the first of: the publisher, the person in the book, the donor.
        if (sted is not null && (PublishingPlaces.Contains(sted) || (person is null && fra is null)))
        {
            item.PlaceName = sted;
            sted = null;
        }

        FieldCleaner.Person(item, row.Forfatter, "forfatter");
        FieldCleaner.Person(item, person, "ejer", place: sted);
        FieldCleaner.Person(item, fra, "donor", place: person is null ? sted : null);

        return item;
    }

    // One remark is only a web address: that becomes a link, not a remark.
    private static void Remarks(ItemDraft item, string? raw)
    {
        string? text = Text.Clean(raw);
        if (text is not null && Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)
            && uri.Scheme is "http" or "https")
        {
            item.Links.Add(new LinkDraft(text, "external"));
            return;
        }

        item.Remarks = text;
    }
}
