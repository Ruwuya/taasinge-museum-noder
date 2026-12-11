using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>Basic text cleaning used on every field.</summary>
public static partial class Text
{
    /// <summary>
    /// Trims the text and collapses repeated whitespace to one space.
    /// Empty or whitespace-only text becomes null, so it is stored as NULL.
    /// </summary>
    public static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return Whitespace().Replace(text.Trim(), " ");
    }

    // One or more whitespace characters (spaces, tabs, line breaks).
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
