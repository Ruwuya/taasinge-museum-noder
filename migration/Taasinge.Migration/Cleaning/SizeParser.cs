using System.Globalization;
using System.Text.RegularExpressions;

namespace Taasinge.Migration.Cleaning;

/// <summary>
/// Parses sizes like "27 × 34", "12,5 x 18,5" or "14,5  10,5" (centimetres)
/// into millimetres.
/// </summary>
/// <remarks>
/// Assumes the first number is the width and the second the height.
/// This is still an open question for the museum.
/// </remarks>
public static partial class SizeParser
{
    public static bool TryParse(string? text, out decimal widthMm, out decimal heightMm)
    {
        widthMm = 0;
        heightMm = 0;

        if (text is null)
        {
            return false;
        }

        Match match = SizePattern().Match(text.Trim());
        if (!match.Success)
        {
            return false;
        }

        widthMm = CentimetresToMillimetres(match.Groups["width"].Value);
        heightMm = CentimetresToMillimetres(match.Groups["height"].Value);

        // The database only allows sizes greater than 0.
        return widthMm > 0 && heightMm > 0;
    }

    private static decimal CentimetresToMillimetres(string number)
    {
        // Access data uses both "12,5" and "12.5"; InvariantCulture expects a dot.
        decimal centimetres = decimal.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture);
        return centimetres * 10;
    }

    // number, then "×" or "x" (with or without spaces) or just spaces, then number.
    // A number is digits with an optional decimal part: 12 / 12,5 / 12.5
    [GeneratedRegex(@"^(?<width>\d+(?:[.,]\d+)?)(?:\s*[×xX]\s*|\s+)(?<height>\d+(?:[.,]\d+)?)$")]
    private static partial Regex SizePattern();
}
