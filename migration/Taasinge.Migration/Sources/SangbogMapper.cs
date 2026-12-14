using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>Converts rows from the Access table "Sangbøger" into cleaned items.</summary>
public class SangbogMapper(List<Issue> issues)
{
    public const string TableName = "Sangbøger";

    public ItemDraft Map(SangbogRow row)
    {
        string id = Text.Clean(row.Id) ?? "(no id)";

        var item = new ItemDraft
        {
            SourceTable = TableName,
            SourceId = id,
            RawRow = row,
            ItemType = "Sangbog",
            Title = Text.Clean(row.Bogtitel) ?? MissingTitle(id),

            // Plain text columns: only cleaned.
            Edition = Text.Clean(row.Udgave),
            Remarks = Text.Clean(row.Bemaerkninger),
            Description = Text.Clean(row.AndetIndhold),

            // Lookups: kept as names. Spelling variants are merged in step 4.
            PublisherName = Text.Clean(row.ForlagTrykkeri),
            PlaceName = Text.Clean(row.By),
            LocationName = Text.Clean(row.Placering) is { } placering ? Capitalise(placering) : null,
        };

        MapSize(row, item);
        MapYear(row, item);
        item.PageCount = MapCount(id, "Antal sider", row.AntalSider);
        item.SongCount = MapCount(id, "Antal sange", row.AntalSange);
        MapChordSymbols(row, item);
        MapToc(row, item);

        if (Text.Clean(row.Noder) is { } noder)
        {
            item.Notation = ValueMaps.NormaliseNotation(noder);
        }

        // People: still the whole text. Splitting "A og B" and merging variants is step 4.
        AddPerson(item, row.Udgivere, "udgiver");
        AddPerson(item, row.Ved, "ved");
        AddPerson(item, row.Donator, "donor");

        return item;
    }

    // The volunteers' own convention in Access for a book without a title. Square brackets
    // mean "added by the cataloguer, not printed on the item" (as in library cataloguing).
    public const string MissingTitleText = "[titel mangler]";

    private string MissingTitle(string id)
    {
        AddIssue(id, "Bogtitel", null, $"No title; stored as \"{MissingTitleText}\"");
        return MissingTitleText;
    }

    private void MapSize(SangbogRow row, ItemDraft item)
    {
        string? text = Text.Clean(row.Stoerrelse);
        if (text is null)
        {
            return;
        }

        if (SizeParser.TryParse(text, out decimal width, out decimal height))
        {
            item.WidthMm = width;
            item.HeightMm = height;
        }
        else
        {
            AddIssue(item.SourceId, "Størrelse", text, "Not a size like \"27 × 34\" (cm)");
        }
    }

    private void MapYear(SangbogRow row, ItemDraft item)
    {
        string? text = Text.Clean(row.Aarstal);
        if (text is null)
        {
            return;
        }

        if (YearParser.TryParse(text, out short from, out short to))
        {
            item.YearFrom = from;
            item.YearTo = to;
        }
        else
        {
            AddIssue(item.SourceId, "Årstal", text,
                $"No valid year between {YearParser.MinYear} and {YearParser.MaxYear}");
        }

        // Keep the original text when it was more than a plain year, e.g. "ca. 1920" or "0".
        if (!YearParser.IsPlainYear(text))
        {
            item.DateNote = text;
        }
    }

    private uint? MapCount(string id, string column, string? raw)
    {
        string? text = Text.Clean(raw);
        if (text is null)
        {
            return null;
        }

        if (CountParser.TryParse(text, out uint count))
        {
            return count;
        }

        AddIssue(id, column, text, "Not a whole number greater than 0");
        return null;
    }

    private void MapChordSymbols(SangbogRow row, ItemDraft item)
    {
        string? text = Text.Clean(row.Becifringer);
        if (text is null)
        {
            return;
        }

        if (ValueMaps.TryParseChordSymbols(text, out bool hasChords))
        {
            item.HasChordSymbols = hasChords;
        }
        else
        {
            AddIssue(item.SourceId, "becifringer", text, "Expected ja, mange or nej");
        }
    }

    private void MapToc(SangbogRow row, ItemDraft item)
    {
        string? text = Text.Clean(row.Indholdsfortegnelse);
        if (text is null)
        {
            return;
        }

        if (ValueMaps.TryParseToc(text, out string? status, out string? url))
        {
            item.TocStatus = status;
            if (url is not null)
            {
                item.Links.Add(new LinkDraft(url, "toc"));
            }
        }
        else
        {
            AddIssue(item.SourceId, "Indholdsfortegnelse", text, "Unknown table-of-contents status");
        }
    }

    private static void AddPerson(ItemDraft item, string? raw, string role)
    {
        if (Text.Clean(raw) is { } name)
        {
            item.People.Add(new PersonDraft(name, role));
        }
    }

    // "bunke" -> "Bunke"
    private static string Capitalise(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private void AddIssue(string id, string column, string? value, string problem) =>
        issues.Add(new Issue(TableName, id, column, value, problem));
}
