namespace Taasinge.Migration.Mappings;

/// <summary>Helpers for finding spelling variants of the same name.</summary>
public static class Similarity
{
    /// <summary>
    /// Lowercase letters and digits only: "N. Joh.  Laursen" and "N.Joh. Laursen" both become
    /// "njohlaursen", so differences in spaces, dots and case do not count.
    /// "aa" counts as "å" (old and new Danish spelling): "Faaborg" and "Fåborg" get the same key.
    /// </summary>
    public static string Key(string text) =>
        new string(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()).Replace("aa", "å");

    /// <summary>
    /// Levenshtein distance: how many single letters must be inserted, deleted or
    /// replaced to turn a into b. "hansn" -> "hansen" is 1 (insert e).
    /// </summary>
    public static int Distance(string a, string b)
    {
        // previous[j] = distance between the first i-1 letters of a and the first j letters of b.
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];

        for (int j = 0; j <= b.Length; j++)
        {
            previous[j] = j; // "" -> first j letters of b: j insertions
        }

        for (int i = 1; i <= a.Length; i++)
        {
            current[0] = i; // first i letters of a -> "": i deletions

            for (int j = 1; j <= b.Length; j++)
            {
                int replace = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                int delete = previous[j] + 1;
                int insert = current[j - 1] + 1;
                current[j] = Math.Min(replace, Math.Min(delete, insert));
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }

    /// <summary>
    /// True if two keys are probably the same name: equal, or a few typos apart.
    /// Short names must match exactly, because "Ry" and "By" are different places, and two
    /// typos are only allowed in long names: "Helsingfors" and "Helsingborg" are two letters apart
    /// but different cities.
    /// </summary>
    public static bool IsProbablySame(string keyA, string keyB)
    {
        if (keyA == keyB)
        {
            return true;
        }

        int shortest = Math.Min(keyA.Length, keyB.Length);
        int allowed = shortest >= 15 ? 2 : shortest >= 5 ? 1 : 0;

        return allowed > 0 && Distance(keyA, keyB) <= allowed;
    }
}
