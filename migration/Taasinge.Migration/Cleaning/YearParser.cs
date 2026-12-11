using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Finds the year or year range in texts like "1914", "1890-1910", "ca. 1920" or "o.1920".
/// </summary>
public static partial class YearParser
{
    // Same limits as the CHECK constraints on item.year_from / year_to.
    public const int MinYear = 1500;
    public const int MaxYear = 2100;

    /// <summary>
    /// A single year gives yearFrom == yearTo. Two years give a range.
    /// Returns false if there is no valid year, more than two, or the range is backwards.
    /// </summary>
    public static bool TryParse(string? text, out short yearFrom, out short yearTo)
    {
        yearFrom = 0;
        yearTo = 0;

        if (text is null)
        {
            return false;
        }

        List<short> years = FourDigits().Matches(text)
            .Select(m => short.Parse(m.Value))
            .ToList();

        if (years.Count is 0 or > 2 || years.Any(y => y < MinYear || y > MaxYear))
        {
            return false;
        }

        yearFrom = years[0];
        yearTo = years[^1]; // last element: the same year if there is only one

        return yearTo >= yearFrom;
    }

    /// <summary>True if the text is nothing but one plain year, e.g. "1914".</summary>
    public static bool IsPlainYear(string text) => PlainYear().IsMatch(text.Trim());

    // Four digits that are not part of a longer number.
    [GeneratedRegex(@"(?<!\d)\d{4}(?!\d)")]
    private static partial Regex FourDigits();

    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex PlainYear();
}
