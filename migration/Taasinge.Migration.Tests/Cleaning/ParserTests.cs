using Taasinge.Migration.Cleaning;

namespace Taasinge.Migration.Tests.Cleaning;

// The test values are real values from the Access database.

public class TextTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  Gyldendal  ", "Gyldendal")]
    [InlineData("Jens Peter  Larsen", "Jens Peter Larsen")]
    public void Clean_TrimsCollapsesAndTurnsEmptyIntoNull(string? input, string? expected)
    {
        Assert.Equal(expected, Text.Clean(input));
    }
}

public class SizeParserTests
{
    [Theory]
    [InlineData("27 × 34", 270, 340)]
    [InlineData("9,5 × 13,5", 95, 135)]
    [InlineData("12.5 × 8,5", 125, 85)]   // dot and comma mixed
    [InlineData("12,5 x 18,5", 125, 185)] // letter x instead of ×
    [InlineData("14,5× 9", 145, 90)]      // no space before ×
    [InlineData("14,5  10,5", 145, 105)]  // separator missing
    public void TryParse_ValidSizes_ReturnsMillimetres(string input, decimal width, decimal height)
    {
        Assert.True(SizeParser.TryParse(input, out decimal w, out decimal h));
        Assert.Equal(width, w);
        Assert.Equal(height, h);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("stor")]
    [InlineData("27")]
    [InlineData("27 × 34 × 2")]
    [InlineData("0 × 34")]
    public void TryParse_InvalidSizes_ReturnsFalse(string? input)
    {
        Assert.False(SizeParser.TryParse(input, out _, out _));
    }
}

public class YearParserTests
{
    [Theory]
    [InlineData("1914", 1914, 1914)]
    [InlineData("ca. 1920", 1920, 1920)]
    [InlineData("o.1920", 1920, 1920)]
    [InlineData("1890-1910", 1890, 1910)]
    public void TryParse_ValidYears(string input, short from, short to)
    {
        Assert.True(YearParser.TryParse(input, out short f, out short t));
        Assert.Equal(from, f);
        Assert.Equal(to, t);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("130")]
    [InlineData("1450")]            // before 1500
    [InlineData("1910-1890")]       // backwards range
    [InlineData("1900, 1910, 1920")] // more than two years
    [InlineData("12345")]           // five digits is not a year
    public void TryParse_InvalidYears_ReturnsFalse(string? input)
    {
        Assert.False(YearParser.TryParse(input, out _, out _));
    }
}

public class CountParserTests
{
    [Theory]
    [InlineData("128", 128u)]
    [InlineData(" 14 ", 14u)]
    public void TryParse_ValidCounts(string input, uint expected)
    {
        Assert.True(CountParser.TryParse(input, out uint count));
        Assert.Equal(expected, count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("8 + 10")]
    [InlineData("+5")]
    [InlineData("-3")]
    [InlineData("ca. 100")]
    public void TryParse_InvalidCounts_ReturnsFalse(string? input)
    {
        Assert.False(CountParser.TryParse(input, out _));
    }
}

public class ValueMapsTests
{
    [Theory]
    [InlineData("skal scannes", "skal scannes", null)]
    [InlineData("Sdkal scannes", "skal scannes", null)]
    [InlineData("(ingen)", "ingen", null)]
    [InlineData("id12_mads_hansen", "fil", null)]
    [InlineData("https://hojskolesangbogen.dk/x", "link", "https://hojskolesangbogen.dk/x")]
    public void TryParseToc_KnownValues(string input, string status, string? url)
    {
        Assert.True(ValueMaps.TryParseToc(input, out string? s, out string? u));
        Assert.Equal(status, s);
        Assert.Equal(url, u);
    }

    [Fact]
    public void TryParseToc_UnknownValue_ReturnsFalse()
    {
        Assert.False(ValueMaps.TryParseToc("måske", out _, out _));
    }

    [Theory]
    [InlineData("Klavernoder", "klaver")]
    [InlineData("malodistemmer", "melodistemme")]
    [InlineData("Guitarnoder", "guitarnoder")] // unknown: only lowercased
    public void NormaliseNotation(string input, string expected)
    {
        Assert.Equal(expected, ValueMaps.NormaliseNotation(input));
    }
}

public class VoiceParserTests
{
    // Real values from the "stemmer" column in korsange.
    [Theory]
    [InlineData("Sopran, alt, tenor, bas", new[] { "Sopran", "Alt", "Tenor", "Bas" })]
    [InlineData("Sopran-Alt-Tenor-Bas", new[] { "Sopran", "Alt", "Tenor", "Bas" })]
    [InlineData("SATB", new[] { "Sopran", "Alt", "Tenor", "Bas" })]
    [InlineData("4 st. kor SATB", new[] { "Sopran", "Alt", "Tenor", "Bas" })]
    [InlineData("Sopran-Alt-Bas", new[] { "Sopran", "Alt", "Bas" })]
    [InlineData("Tenor 1 + 2 og Bas 1 + 2", new[] { "Tenor", "Bas" })]
    [InlineData("Sopran 1 + sopran 2", new[] { "Sopran" })]           // each voice once
    [InlineData("2do tenor", new[] { "Tenor" })]
    [InlineData("Sopran-Alt(-Tenor-Bas)", new[] { "Sopran", "Alt", "Tenor", "Bas" })]
    public void FindsTheVoices(string input, string[] expected)
    {
        Assert.Equal(expected, VoiceParser.Parse(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("4 st. kor")]
    [InlineData("Herrekor")]
    [InlineData("To stemmer")]
    [InlineData("stemmer til ledsagende salonorkester")] // "alt" inside a word does not count
    public void VagueTextsNameNoVoices(string? input)
    {
        Assert.Empty(VoiceParser.Parse(input));
    }
}

public class InstrumentParserTests
{
    // Real values from the "instrument" column in lager.
    [Theory]
    [InlineData("violin + klaver", new[] { "Violin", "Klaver" })]
    [InlineData("klaver violin", new[] { "Klaver", "Violin" })]
    [InlineData("Violin, mandolin, blæsere", new[] { "Violin", "Mandolin" })]
    [InlineData("Klaver, blokfløjte", new[] { "Klaver", "Blokfløjte" })] // not "Fløjte"
    [InlineData("Tromboen og kornet", new[] { "Trombone", "Kornet" })]
    [InlineData("Salonorkester", new string[0])]
    [InlineData("bl.a. harmoniumskole", new string[0])]
    [InlineData(null, new string[0])]
    public void FindsTheInstruments(string? input, string[] expected)
    {
        Assert.Equal(expected, InstrumentParser.Parse(input, out List<string> unclear));
        Assert.Empty(unclear);
    }

    [Theory]
    [InlineData("Violin, Cello, Bas", new[] { "Violin", "Cello" }, "Bas")]
    [InlineData("Bassoon, Klarinet, fagot", new[] { "Klarinet", "Fagot" }, "Bassoon")]
    public void ReportsUnclearWords(string input, string[] expected, string expectedUnclear)
    {
        Assert.Equal(expected, InstrumentParser.Parse(input, out List<string> unclear));
        Assert.Equal([expectedUnclear], unclear);
    }
}
