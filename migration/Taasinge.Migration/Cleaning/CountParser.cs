using System.Globalization;

namespace Taasinge.Migration.Cleaning;

/// <summary>Parses page and song counts.</summary>
public static class CountParser
{
    /// <summary>
    /// Accepts only a whole number greater than 0 ("128").
    /// Anything else ("8 + 10", "0", "ca. 100") is left for a person to check,
    /// instead of guessing what it means.
    /// </summary>
    public static bool TryParse(string? text, out uint count)
    {
        count = 0;

        if (text is null || !uint.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out uint value))
        {
            return false;
        }

        // NumberStyles.None: digits only, no sign, spaces or thousands separators.
        count = value;
        return count > 0; // the database requires counts greater than 0
    }
}
