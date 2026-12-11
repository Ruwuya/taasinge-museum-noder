using CsvHelper;

namespace Taasinge.Migration.Mappings;

/// <summary>One row of publishers.csv or places.csv: an Access spelling and the name to use.</summary>
[CsvRecord]
public partial class NameMappingRow
{
    [CsvColumn("original")]
    public string Original { get; set; } = "";

    /// <summary>The name to store. Empty = not a real publisher/place, store nothing.</summary>
    [CsvColumn("navn")]
    public string? Name { get; set; }

    /// <summary>"ja" when a person has checked the row.</summary>
    [CsvColumn("tjekket")]
    public string? Checked { get; set; }
}

/// <summary>
/// One row of people.csv. An Access text that holds several people has one row per person,
/// all with the same original.
/// </summary>
[CsvRecord]
public partial class PersonMappingRow
{
    [CsvColumn("original")]
    public string Original { get; set; } = "";

    /// <summary>The person's name. Empty = not a person (e.g. "[ulæseligt]"), store nothing.</summary>
    [CsvColumn("navn")]
    public string? Name { get; set; }

    /// <summary>"person" or "organisation" (person.kind).</summary>
    [CsvColumn("type")]
    public string? Kind { get; set; }

    /// <summary>Place the person is from (person.place_id).</summary>
    [CsvColumn("sted")]
    public string? Place { get; set; }

    /// <summary>Anything else from the text, e.g. "kantor i Stege" (person.note).</summary>
    [CsvColumn("note")]
    public string? Note { get; set; }

    [CsvColumn("tjekket")]
    public string? Checked { get; set; }
}

/// <summary>
/// Reads and writes mapping files. They are written with ";" and a UTF-8 byte order mark,
/// so Danish Excel and LibreOffice open them with the right columns and æøå.
/// Reading detects the separator, so files downloaded from Google Sheets (",") work too.
/// </summary>
public static class MappingFile
{
    // No Separator set: CsvHelper detects it from the first lines (",", ";", tab or "|").
    private static readonly CsvReaderOptions ReadOptions = new();
    private static readonly CsvWriterOptions WriteOptions = new() { Separator = ';', WriteByteOrderMark = true };

    public const string Checked = "ja";
    public const string NotChecked = "nej";

    // CsvHelper's source generator needs the concrete type at each GetRecords/WriteRecords
    // call, which is why there are two small methods per direction instead of one generic one.

    public static List<NameMappingRow> ReadNames(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        using var stream = File.OpenRead(path);
        using var csv = CsvReader.Create(stream, ReadOptions);
        return csv.GetRecords<NameMappingRow>().ToList();
    }

    public static List<PersonMappingRow> ReadPeople(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        using var stream = File.OpenRead(path);
        using var csv = CsvReader.Create(stream, ReadOptions);
        return csv.GetRecords<PersonMappingRow>().ToList();
    }

    /// <summary>
    /// Adds the suggested rows whose original is not in the file yet, and keeps every
    /// existing row as it is. Running the suggestions again never overwrites what a person
    /// has corrected; it only adds values that are new in the Access data.
    /// </summary>
    /// <returns>The number of originals that were added.</returns>
    public static int AddMissing<T>(List<T> existing, IEnumerable<T> suggested, Func<T, string> originalOf)
    {
        var known = existing.Select(originalOf).ToHashSet();
        var added = suggested.Where(row => !known.Contains(originalOf(row))).ToList();
        existing.AddRange(added);
        return added.Select(originalOf).Distinct().Count();
    }

    public static void WriteNames(string path, IEnumerable<NameMappingRow> rows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        using var csv = CsvWriter.Create(stream, WriteOptions);
        csv.WriteRecords(rows);
    }

    public static void WritePeople(string path, IEnumerable<PersonMappingRow> rows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var stream = File.Create(path);
        using var csv = CsvWriter.Create(stream, WriteOptions);
        csv.WriteRecords(rows);
    }
}
