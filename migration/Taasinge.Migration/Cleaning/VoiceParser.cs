using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Finds the voice parts in texts like "Sopran, alt, tenor, bas", "SATB",
/// "Sopran-Alt-Bas" or "Tenor 1 + 2 og Bas 1 + 2".
/// </summary>
/// <remarks>
/// Vague texts ("4 st. kor", "Herrekor", "To stemmer") name no specific voices and
/// give an empty list. The text itself is kept in item.notation either way.
/// </remarks>
public static partial class VoiceParser
{
    /// <summary>The voices, in the usual order. These become rows in the instrument table.</summary>
    public static readonly string[] Voices = ["Sopran", "Alt", "Tenor", "Bas"];

    public static List<string> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // "SATB" is the usual short form of soprano, alto, tenor, bass.
        if (Satb().IsMatch(text))
        {
            found.UnionWith(Voices);
        }

        foreach (Match match in VoiceWord().Matches(text))
        {
            found.Add(match.Value);
        }

        // Same spelling and order every time, whatever the text looked like.
        return Voices.Where(found.Contains).ToList();
    }

    [GeneratedRegex(@"\bSATB\b", RegexOptions.IgnoreCase)]
    private static partial Regex Satb();

    // Whole words only: "alt" must not match inside "salonorkester".
    [GeneratedRegex(@"\b(sopran|alt|tenor|bas)\b", RegexOptions.IgnoreCase)]
    private static partial Regex VoiceWord();
}
