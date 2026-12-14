using CsvHelper;

namespace Taasinge.Migration.Sources;

/// <summary>One row of the Access table "Horne-hylden" (music on one shelf), exactly as exported.</summary>
[CsvRecord]
public partial class HorneHyldeRow
{
    [CsvColumn("Id")]
    public string? Id { get; set; }

    [CsvColumn("Bogtitel")]
    public string? Bogtitel { get; set; }

    [CsvColumn("Første nummer")]
    public string? FoersteNummer { get; set; }

    [CsvColumn("Bemærkninger")]
    public string? Bemaerkninger { get; set; }
}
