using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Finds the instruments in texts like "Violin, mandolin, blæsere" or "violin + klaver".
/// </summary>
/// <remarks>
/// Only known words are used. Ensembles ("Salonorkester", "Damekor") and vague words ("mange",
/// "blæsere") are not instruments; the text itself is kept in item.notation either way.
/// </remarks>
public static partial class InstrumentParser
{
    // Spelling in Access -> name in the instrument table.
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["violin"] = "Violin",
        ["cello"] = "Cello",
        ["mandolin"] = "Mandolin",
        ["guitar"] = "Guitar",
        ["klaver"] = "Klaver",
        ["fløjte"] = "Fløjte",
        ["blokfløjte"] = "Blokfløjte",
        ["klarinet"] = "Klarinet",
        ["fagot"] = "Fagot",
        ["trompet"] = "Trompet",
        ["kornet"] = "Kornet",
        ["trombone"] = "Trombone",
        ["tromboen"] = "Trombone", // typo in lager
    };

    // "Bas" is also a singing voice, and "Bassoon" stands next to "fagot" (the same instrument),
    // so it may be a typo for "Basun". Reported instead of guessed.
    private static readonly HashSet<string> UnclearWords =
        new(StringComparer.OrdinalIgnoreCase) { "bas", "bassoon" };

    /// <param name="unclear">Words that look like an instrument but can mean several things.</param>
    public static List<string> Parse(string? text, out List<string> unclear)
    {
        var found = new List<string>();
        unclear = [];

        foreach (Match match in Word().Matches(text ?? ""))
        {
            if (Names.TryGetValue(match.Value, out string? name))
            {
                if (!found.Contains(name))
                {
                    found.Add(name);
                }
            }
            else if (UnclearWords.Contains(match.Value))
            {
                unclear.Add(match.Value);
            }
        }

        return found;
    }

    // Whole words, so "fløjte" is not found inside "blokfløjte".
    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();
}
