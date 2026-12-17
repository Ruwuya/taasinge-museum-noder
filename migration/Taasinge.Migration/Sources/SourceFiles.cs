using CsvHelper;
using Taasinge.Migration.Cleaning;
using Taasinge.Migration.Drafts;

namespace Taasinge.Migration.Sources;

/// <summary>
/// Reads every Access table that is migrated so far and turns its rows into cleaned items.
/// To add a table: write a XxxRow and a XxxMapper, then add two lines here.
/// </summary>
public static class SourceFiles
{
    public static List<ItemDraft> ReadAll(string csvFolder, List<Issue> issues)
    {
        var items = new List<ItemDraft>();

        var sangbog = new SangbogMapper(issues);
        items.AddRange(ReadSangboger(csvFolder).Select(sangbog.Map));

        var korsang = new KorsangMapper(issues);
        items.AddRange(ReadKorsange(csvFolder).Select(korsang.Map));

        var horneHylde = new HorneHyldeMapper(issues);
        items.AddRange(ReadHorneHylden(csvFolder).Select(horneHylde.Map));

        var boeger = new BoegerMapper(issues);
        items.AddRange(ReadBoeger(csvFolder).Select(boeger.Map));

        var lager = new LagerMapper(issues);
        items.AddRange(ReadLager(csvFolder).Select(lager.Map));

        return items;
    }

    // One method per table: CsvHelper's source generator writes the reading code for the
    // concrete type at each GetRecords<T> call.

    private static List<SangbogRow> ReadSangboger(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "Sangbøger.csv"));
        using var csv = CsvReader.Create(stream);
        List<SangbogRow> rows = csv.GetRecords<SangbogRow>().ToList();
        Console.WriteLine($"Read {rows.Count,4} rows from Sangbøger");
        return rows;
    }

    private static List<KorsangRow> ReadKorsange(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "korsange.csv"));
        using var csv = CsvReader.Create(stream);
        List<KorsangRow> rows = csv.GetRecords<KorsangRow>().ToList();
        Console.WriteLine($"Read {rows.Count,4} rows from korsange");
        return rows;
    }

    private static List<HorneHyldeRow> ReadHorneHylden(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "Horne-hylden.csv"));
        using var csv = CsvReader.Create(stream);
        List<HorneHyldeRow> rows = csv.GetRecords<HorneHyldeRow>().ToList();
        Console.WriteLine($"Read {rows.Count,4} rows from Horne-hylden");
        return rows;
    }

    private static List<BoegerRow> ReadBoeger(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "boeger.csv"));
        using var csv = CsvReader.Create(stream);
        List<BoegerRow> rows = csv.GetRecords<BoegerRow>().ToList();
        Console.WriteLine($"Read {rows.Count,4} rows from boeger");
        return rows;
    }

    private static List<LagerRow> ReadLager(string folder)
    {
        using var stream = File.OpenRead(Path.Combine(folder, "lager.csv"));
        using var csv = CsvReader.Create(stream);
        List<LagerRow> rows = csv.GetRecords<LagerRow>().ToList();
        Console.WriteLine($"Read {rows.Count,4} rows from lager");
        return rows;
    }
}
