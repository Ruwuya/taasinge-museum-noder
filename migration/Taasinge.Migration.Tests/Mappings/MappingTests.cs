using Taasinge.Migration.Mappings;

namespace Taasinge.Migration.Tests.Mappings;

public class SimilarityTests
{
    [Theory]
    [InlineData("hansn", "hansen", 1)]
    [InlineData("koldimg", "kolding", 1)]
    [InlineData("abc", "abc", 0)]
    [InlineData("", "abc", 3)]
    [InlineData("helsingfors", "helsingborg", 2)]
    public void Distance(string a, string b, int expected)
    {
        Assert.Equal(expected, Similarity.Distance(a, b));
    }

    [Theory]
    [InlineData("N. Joh.  Laursen", "N.Joh. Laursen")] // spaces and dots do not count
    [InlineData("Faaborg", "Fåborg")]                 // aa = å
    public void Key_IgnoresSpellingDetails(string a, string b)
    {
        Assert.Equal(Similarity.Key(a), Similarity.Key(b));
    }

    [Theory]
    [InlineData("Wilhelm Hansn", "Wilhelm Hansen", true)]
    [InlineData("Kjøbenhavn", "København", true)]
    [InlineData("Koldimg", "Kolding", true)]
    [InlineData("Helsingfors", "Helsingborg", false)] // two different cities
    [InlineData("Ry", "By", false)]                   // short names must match exactly
    public void IsProbablySame(string a, string b, bool expected)
    {
        Assert.Equal(expected, Similarity.IsProbablySame(Similarity.Key(a), Similarity.Key(b)));
    }
}

public class SuggestNamesTests
{
    [Fact]
    public void VariantsGetTheMostCommonSpelling()
    {
        string[] values = ["Wilhelm Hansen", "Wilhelm Hansen", "Wilhelm Hansn", "Gyldendal"];

        List<NameMappingRow> rows = MappingSuggester.SuggestNames(values);

        Assert.Equal("Wilhelm Hansen", rows.Single(r => r.Original == "Wilhelm Hansn").Name);
        Assert.Equal("Gyldendal", rows.Single(r => r.Original == "Gyldendal").Name);
        Assert.All(rows, r => Assert.Equal(MappingFile.NotChecked, r.Checked));
    }
}

public class SplitPeopleTests
{
    private static List<MappingSuggester.PersonSuggestion> Split(string text) => MappingSuggester.Split(text);

    [Fact]
    public void SplitsOnCommaAndOg()
    {
        var people = Split("Ernst J. Borup, H. Engberg-Pedersen, Uffe Grosen og S. Neermann-Jensen");

        Assert.Equal(["Ernst J. Borup", "H. Engberg-Pedersen", "Uffe Grosen", "S. Neermann-Jensen"],
            people.Select(p => p.Name));
    }

    [Fact]
    public void OrganisationIsNotSplitOnOg()
    {
        var person = Assert.Single(Split("KFUM- og KFUK-spejderne i Danmark"));
        Assert.Equal("organisation", person.Kind);
    }

    [Fact]
    public void SurnameThatContainsAnOrganisationWordIsAPerson()
    {
        // "Kirkegård" contains "kirke", but is not a church.
        Assert.Equal(["Niels Vad", "Andreas Kirkegård"], Split("Niels Vad og Andreas Kirkegård").Select(p => p.Name));
    }

    [Fact]
    public void OneWordAfterACommaIsAPlace()
    {
        var person = Assert.Single(Split("Kantor Petersen, Slagelse"));
        Assert.Equal("Kantor Petersen", person.Name);
        Assert.Equal("Slagelse", person.Place);
    }

    [Theory]
    [InlineData("Elias Nielsen, kantor i Stege", "kantor i Stege")] // lowercase
    [InlineData("Elias Nielsen, Kantor i Stege", "Kantor i Stege")] // " i "
    [InlineData("Erna Dahl, 7. klasse", "7. klasse")]               // digits
    [InlineData("Rasmus Hansen, Høng Højskole", "Høng Højskole")]   // organisation after a person
    public void DescriptionAfterACommaIsANote(string text, string note)
    {
        var person = Assert.Single(Split(text));
        Assert.Equal(note, person.Note);
    }

    [Fact]
    public void InitialsAreJoinedToTheNextPart()
    {
        // The comma in "A. P, Berggreen" is a typo, not two people.
        Assert.Equal("A. P Berggreen", Assert.Single(Split("A. P, Berggreen")).Name);
    }

    [Fact]
    public void TextInBracketsIsANoteAndNotSplit()
    {
        var person = Assert.Single(Split("KN [= Knud Nielsen, Bents Fader]"));
        Assert.Equal("KN", person.Name);
        Assert.Equal("= Knud Nielsen, Bents Fader", person.Note);
    }

    [Fact]
    public void OrganisationAfterOrganisationIsANewOrganisation()
    {
        var people = Split("Det danske Spejderkorps, KFUM Spejderne i Danmark");
        Assert.Equal(2, people.Count);
        Assert.All(people, p => Assert.Equal("organisation", p.Kind));
    }
}

public class SuggestPeopleTests
{
    [Fact]
    public void MostCommonSpellingWinsCountingRepeats()
    {
        // "A. P. Berggreen" appears three times, the variant once.
        string[] values = ["A. P. Berggreen", "A. P. Berggreen", "A. P. Berggreen", "A. P, Berggreen"];

        List<PersonMappingRow> rows = MappingSuggester.SuggestPeople(values);

        Assert.All(rows, r => Assert.Equal("A. P. Berggreen", r.Name));
    }
}

public class AddMissingTests
{
    [Fact]
    public void KeepsExistingRowsAndAddsOnlyNewOriginals()
    {
        var existing = new List<NameMappingRow>
        {
            new() { Original = "Wilh. Hansen", Name = "Wilhelm Hansen", Checked = "ja" }, // corrected by a person
        };
        var suggested = new[]
        {
            new NameMappingRow { Original = "Wilh. Hansen", Name = "Wilh. Hansen", Checked = "nej" },
            new NameMappingRow { Original = "Gyldendal", Name = "Gyldendal", Checked = "nej" },
        };

        int added = MappingFile.AddMissing(existing, suggested, r => r.Original);

        Assert.Equal(1, added);
        Assert.Equal("Wilhelm Hansen", existing.Single(r => r.Original == "Wilh. Hansen").Name);
        Assert.Contains(existing, r => r.Original == "Gyldendal");
    }
}

public class KnownNamesTests
{
    [Fact]
    public void NewPublisherVariantGetsTheApprovedName()
    {
        // "Det Schønbergske Forlag" was corrected by a person; a new typo should get that name,
        // not the most common spelling in the data.
        string[] values = ["Det Schønbergske Forlg", "Det Schønbergske Forlg"];

        var rows = MappingSuggester.SuggestNames(values, knownNames: ["Det Schønbergske Forlag"]);

        Assert.Equal("Det Schønbergske Forlag", Assert.Single(rows).Name);
    }

    [Fact]
    public void NewPersonTextGetsTheApprovedSpelling()
    {
        var rows = MappingSuggester.SuggestPeople(["N.Johan Laursen"], knownNames: ["N. Johan Laursen"]);

        Assert.Equal("N. Johan Laursen", Assert.Single(rows).Name);
    }
}
