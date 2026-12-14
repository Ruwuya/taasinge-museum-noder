using CsvHelper;

namespace Taasinge.Migration.Sources;

/// <summary>One row of the Access table "boeger" (music books), exactly as exported.</summary>
[CsvRecord]
public partial class BoegerRow
{
    [CsvColumn("Id")]
    public string? Id { get; set; }

    [CsvColumn("Bogtitel")]
    public string? Bogtitel { get; set; }

    [CsvColumn("forfatter")]
    public string? Forfatter { get; set; }

    [CsvColumn("Forlag/trykkeri")]
    public string? ForlagTrykkeri { get; set; }

    [CsvColumn("udgivet")]
    public string? Udgivet { get; set; }

    [CsvColumn("fra")]
    public string? Fra { get; set; }

    [CsvColumn("person")]
    public string? Person { get; set; }

    [CsvColumn("sted")]
    public string? Sted { get; set; }

    [CsvColumn("Bemærkninger")]
    public string? Bemaerkninger { get; set; }
}
