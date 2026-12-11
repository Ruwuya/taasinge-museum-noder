using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Turns the free-text values of small "status" columns into a fixed set of values.
/// </summary>
public static partial class ValueMaps
{
    /// <summary>
    /// "becifringer" (chord symbols). Returns null and false for values it does not know.
    /// </summary>
    public static bool TryParseChordSymbols(string text, out bool hasChords)
    {
        switch (text.ToLowerInvariant())
        {
            case "ja":
            case "mange":
                hasChords = true;
                return true;
            case "nej":
                hasChords = false;
                return true;
            default:
                hasChords = false;
                return false;
        }
    }

    // Known spellings of the table-of-contents status, lowercased.
    private static readonly Dictionary<string, string> TocStatuses = new()
    {
        ["skal scannes"] = "skal scannes",
        ["sdkal scannes"] = "skal scannes", // typo in Access
        ["nej"] = "nej",                    // meaning not confirmed yet (open question)
        ["ja"] = "ja",
        ["(ingen)"] = "ingen",
        ["på forsiden"] = "på forsiden",
    };

    /// <summary>
    /// "Indholdsfortegnelse" holds three kinds of values:
    /// a status ("skal scannes"), a link (https://...) or a file reference (id12, id13_højskole1900).
    /// </summary>
    /// <param name="status">The status to store in item.toc_status.</param>
    /// <param name="url">Set when the value is a link; becomes an item_link of kind "toc".</param>
    public static bool TryParseToc(string text, out string? status, out string? url)
    {
        status = null;
        url = null;

        if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            status = "link";
            url = text;
            return true;
        }

        if (TocFileReference().IsMatch(text))
        {
            // Probably a table-of-contents file on tage01.dk. The reference itself is
            // kept in legacy_record until we know how to turn it into a link.
            status = "fil";
            return true;
        }

        return TocStatuses.TryGetValue(text.ToLowerInvariant(), out status);
    }

    // Spelling variants of the "Noder" column, lowercased. Values not listed are kept as they are.
    private static readonly Dictionary<string, string> Notations = new()
    {
        ["klaver"] = "klaver",
        ["klavernoder"] = "klaver",
        ["klaverstemme"] = "klaver",
        ["melodistemme"] = "melodistemme",
        ["melodistemmer"] = "melodistemme",
        ["malodistemmer"] = "melodistemme", // typo
        ["melodi og klaver"] = "melodi og klaver",
        ["mellodi og klaver"] = "melodi og klaver", // typo
        ["melodistemme og klaver"] = "melodi og klaver",
        ["(ingen noder)"] = "ingen",
    };

    /// <summary>Normalises "Noder": known variants get one spelling, the rest is lowercased.</summary>
    public static string NormaliseNotation(string text)
    {
        string lower = text.ToLowerInvariant();
        return Notations.TryGetValue(lower, out string? normalised) ? normalised : lower;
    }

    // "id" + digits, optionally followed by _something: id02, id12_mads_hansen, id11_højskole.pdf
    [GeneratedRegex(@"^id\d+(_.*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex TocFileReference();
}
