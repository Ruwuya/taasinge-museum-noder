using System.Text.RegularExpressions;
using Taasinge.Migration.Cleaning;

namespace Taasinge.Migration.Mappings;

/// <summary>
/// Writes the first draft of the mapping files. Everything it suggests is marked
/// "tjekket = nej": a person goes through the file and corrects it.
/// </summary>
public static partial class MappingSuggester
{
    // ---------------------------------------------------------------
    // Publishers and places: one Access spelling -> one name
    // ---------------------------------------------------------------

    /// <summary>
    /// Groups spelling variants ("Wilhelm Hansn", "Wilhelm Hansen") and suggests the most
    /// common spelling for all of them.
    /// </summary>
    /// <param name="values">Every value as it appears in the data, repeats included.</param>
    /// <param name="knownNames">Names a person has already approved in the file. A new value
    /// that is a spelling variant of one of them gets that name suggested.</param>
    public static List<NameMappingRow> SuggestNames(IEnumerable<string> values, IEnumerable<string>? knownNames = null)
    {
        // Most common first, so the most common spelling becomes the suggested name.
        var byCount = values
            .GroupBy(v => v)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => g.Key);

        // Approved names first, so they win over spellings found in the data.
        var chosen = (knownNames ?? [])
            .Distinct()
            .Select(name => (Name: name, Key: Similarity.Key(name)))
            .ToList();
        var rows = new List<NameMappingRow>();

        foreach (string value in byCount)
        {
            string key = Similarity.Key(value);
            string? match = chosen.FirstOrDefault(c => Similarity.IsProbablySame(c.Key, key)).Name;

            if (match is null)
            {
                chosen.Add((Name: value, Key: key));
            }

            rows.Add(new NameMappingRow
            {
                Original = value,
                Name = match ?? value,
                Checked = MappingFile.NotChecked,
            });
        }

        // Sorted by suggested name, so the variants of one name are next to each other.
        return rows
            .OrderBy(r => r.Name, StringComparer.CurrentCulture)
            .ThenBy(r => r.Original, StringComparer.CurrentCulture)
            .ToList();
    }

    // ---------------------------------------------------------------
    // People: one Access text -> zero, one or more people
    // ---------------------------------------------------------------

    /// <summary>A person found in a text, before it becomes a row in people.csv.</summary>
    public record PersonSuggestion(string Name, string Kind, string? Place, string? Note);

    /// <param name="values">Every text from the people columns, repeats included.</param>
    /// <param name="knownNames">Names a person has already approved in people.csv. They are
    /// used for every new name with the same key ("N.Johan Laursen" -> "N. Johan Laursen").</param>
    public static List<PersonMappingRow> SuggestPeople(IEnumerable<string> values, IEnumerable<string>? knownNames = null)
    {
        List<string> all = values.ToList();
        var distinct = all.Distinct().ToList();
        var split = distinct.ToDictionary(v => v, Split);

        // The same person is often written in different ways ("N. Joh. Laursen",
        // "N.Joh. Laursen"). Use the most common spelling for every name with the same key,
        // counting how often each text appears in the data (all, not distinct).
        // (No typo matching here: Hansen/Jensen are too close and too common.)
        Dictionary<string, string> spellingByKey = all
            .SelectMany(text => split[text])
            .GroupBy(p => Similarity.Key(p.Name))
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(p => p.Name).OrderByDescending(n => n.Count()).First().Key);

        // Approved names win over spellings found in the data.
        foreach (string known in knownNames ?? [])
        {
            spellingByKey[Similarity.Key(known)] = known;
        }

        return distinct
            .OrderBy(v => v, StringComparer.CurrentCulture)
            .SelectMany(original => split[original].Select(p => new PersonMappingRow
            {
                Original = original,
                Name = spellingByKey[Similarity.Key(p.Name)],
                Kind = p.Kind,
                Place = p.Place,
                Note = p.Note,
                Checked = MappingFile.NotChecked,
            }))
            .ToList();
    }

    /// <summary>
    /// Splits a text like "Ernst J. Borup, H. Engberg-Pedersen og Uffe Grosen" into people.
    /// </summary>
    /// <remarks>
    /// Rules, in order:
    /// <list type="number">
    /// <item>Split on commas: "Kantor Petersen, Slagelse" -> ["Kantor Petersen", "Slagelse"].</item>
    /// <item>A part of only initials is joined to the next part: "A. P, Berggreen" -> "A. P Berggreen".</item>
    /// <item>The first part is the first person (or organisation). People in a part are split on " og " and "/".</item>
    /// <item>A later organisation-like part is a note on a person ("Rasmus Hansen, Høng Højskole"),
    ///       but a new organisation after an organisation.</item>
    /// <item>A later part that starts in lowercase, has digits or " i " ("Kantor i Stege")
    ///       is a note on the person before it.</item>
    /// <item>A later part that is one capitalised word is the place of the person before it
    ///       (a note if the person already has a place).</item>
    /// <item>Anything else is one or more new people.</item>
    /// <item>Text in brackets is never split: "KN [= Knud Nielsen, Bents Fader]" is one person
    ///       with the bracket text as note.</item>
    /// </list>
    /// </remarks>
    public static List<PersonSuggestion> Split(string text)
    {
        // Brackets first: their content becomes a note on the first person.
        string? bracketNote = string.Join(", ", Brackets().Matches(text).Select(m => m.Groups["inside"].Value.Trim()));
        if (bracketNote.Length == 0)
        {
            bracketNote = null;
        }

        string outside = Text.Clean(Brackets().Replace(text, " ")) ?? "";

        List<string> parts = outside
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToList();
        JoinInitials(parts);

        var people = new List<PersonSuggestion>();
        if (parts.Count == 0)
        {
            // Everything was in brackets, e.g. "(a: Hans Chr. Larsen, Salbrovadskolen)":
            // keep the whole text as one person for a person to sort out.
            people.Add(new PersonSuggestion(text, KindOf(text), null, null));
            return people;
        }

        foreach (string name in SplitNames(parts[0]))
        {
            people.Add(new PersonSuggestion(name, KindOf(name), null, null));
        }

        foreach (string part in parts.Skip(1))
        {
            PersonSuggestion last = people[^1];
            bool lastIsPerson = last.Kind == "person";

            if (IsOrganisation(part) && !lastIsPerson)
            {
                people.Add(new PersonSuggestion(part, "organisation", null, null));
            }
            else if (IsOrganisation(part) || char.IsLower(part[0]) || part.Any(char.IsDigit) || part.Contains(" i "))
            {
                people[^1] = AddNote(last, part);
            }
            else if (IsPlace(part))
            {
                people[^1] = last.Place is null ? last with { Place = part } : AddNote(last, part);
            }
            else
            {
                foreach (string name in SplitNames(part))
                {
                    people.Add(new PersonSuggestion(name, KindOf(name), null, null));
                }
            }
        }

        if (bracketNote is not null)
        {
            people[0] = AddNote(people[0], bracketNote);
        }

        return people;
    }

    private static PersonSuggestion AddNote(PersonSuggestion person, string note) =>
        person with { Note = person.Note is null ? note : $"{person.Note}, {note}" };

    /// <summary>
    /// True if the text contains a word that shows it is an organisation: "Rørbæk Skole",
    /// "Pigerealskole", "Spejderkorps", "Klosterkirken". The word must end the word in the text,
    /// optionally with a Danish ending, so "Kirkegård" (a surname) does not count as "kirke".
    /// </summary>
    public static bool IsOrganisation(string text) => OrganisationWord().IsMatch(text);

    private static string KindOf(string name) => IsOrganisation(name) ? "organisation" : "person";

    // "H. Nutzhorn og Ejnar Skovrup" -> two names. An organisation is never split,
    // because "og" is often part of its name ("KFUM- og KFUK-spejderne").
    private static IEnumerable<string> SplitNames(string text) =>
        IsOrganisation(text)
            ? [text]
            : NameSeparator().Split(text).Select(n => n.Trim()).Where(n => n.Length > 0);

    // One capitalised word, letters and hyphens only: "Svendborg", "Ry", "Nørre-Aaby".
    private static bool IsPlace(string text) => PlaceWord().IsMatch(text);

    private static void JoinInitials(List<string> parts)
    {
        for (int i = 0; i < parts.Count - 1; i++)
        {
            if (OnlyInitials().IsMatch(parts[i]))
            {
                parts[i] = $"{parts[i]} {parts[i + 1]}";
                parts.RemoveAt(i + 1);
            }
        }
    }

    [GeneratedRegex(
        @"(forening|skole|kirke|kfum|kfuk|spejder|fdf|radio|forlag|mission|konvent|ministeri|udvalg|" +
        @"korps|liga|fond|studie|samfund|råd|pigekor|hotel|gymnasium|seminari|kompagni|journal|a/s|aps|" +
        @"direktion|afdeling|stiftelse|lærere|venner|baptist)" +
        @"(e|n|en|et|s|ns|ne|rne|er|ers|um)?(?!\p{L})",
        RegexOptions.IgnoreCase)]
    private static partial Regex OrganisationWord();

    // "(...)" or "[...]"; the text inside is in the group "inside".
    [GeneratedRegex(@"[\(\[](?<inside>[^\)\]]*)[\)\]]")]
    private static partial Regex Brackets();

    [GeneratedRegex(@"\s+og\s+|\s*/\s*")]
    private static partial Regex NameSeparator();

    [GeneratedRegex(@"^\p{Lu}[\p{L}-]*$")]
    private static partial Regex PlaceWord();

    // "A. P", "C", "J.J." - one or more capital letters, each with an optional dot.
    [GeneratedRegex(@"^(\p{Lu}\.?\s*)+$")]
    private static partial Regex OnlyInitials();
}
