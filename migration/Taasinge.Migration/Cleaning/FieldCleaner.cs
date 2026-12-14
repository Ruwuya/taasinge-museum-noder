using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Cleans the kinds of fields that several Access tables have (title, size, year, counts...)
/// and reports what it cannot clean. Each mapper creates one for its own table and passes
/// the Access column name, so an issue always says exactly where the value came from.
/// </summary>
public class FieldCleaner(string tableName, List<Issue> issues)
{
    /// <summary>
    /// The volunteers' own convention in Access for an item without a title. Square brackets
    /// mean "added by the cataloguer, not printed on the item" (as in library cataloguing).
    /// </summary>
    public const string MissingTitleText = "[titel mangler]";

    public string Title(string id, string column, string? raw)
    {
        if (Text.Clean(raw) is { } title)
        {
            return title;
        }

        AddIssue(id, column, null, $"No title; stored as \"{MissingTitleText}\"");
        return MissingTitleText;
    }

    public void Size(ItemDraft item, string column, string? raw)
    {
        string? text = Text.Clean(raw);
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
            AddIssue(item.SourceId, column, text, "Not a size like \"27 × 34\" (cm)");
        }
    }

    public void Year(ItemDraft item, string column, string? raw)
    {
        string? text = Text.Clean(raw);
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
            AddIssue(item.SourceId, column, text,
                $"No valid year between {YearParser.MinYear} and {YearParser.MaxYear}");
        }

        // Keep the original text when it was more than a plain year, e.g. "ca. 1920" or "0".
        if (!YearParser.IsPlainYear(text))
        {
            item.DateNote = text;
        }
    }

    public uint? Count(ItemDraft item, string column, string? raw)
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

        AddIssue(item.SourceId, column, text, "Not a whole number greater than 0");
        return null;
    }

    public void ChordSymbols(ItemDraft item, string column, string? raw)
    {
        string? text = Text.Clean(raw);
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
            AddIssue(item.SourceId, column, text, "Expected ja, mange or nej");
        }
    }

    public void Toc(ItemDraft item, string column, string? raw)
    {
        string? text = Text.Clean(raw);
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
            AddIssue(item.SourceId, column, text, "Unknown table-of-contents status");
        }
    }

    /// <summary>Adds the whole text as one person; it is split and matched by NameNormaliser.</summary>
    public static void Person(ItemDraft item, string? raw, string role, string? place = null)
    {
        if (Text.Clean(raw) is { } name)
        {
            item.People.Add(new PersonDraft(name, role, PlaceName: Text.Clean(place)));
        }
    }

    public void AddIssue(string id, string column, string? value, string problem) =>
        issues.Add(new Issue(tableName, id, column, value, problem));
}
