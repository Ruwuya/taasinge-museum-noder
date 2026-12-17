using CsvHelper;

namespace Taasinge.Migration.Sources;

/// <summary>One row of the Access table "lager" (loose music in storage boxes), exactly as exported.</summary>
[CsvRecord]
public partial class LagerRow
{
    [CsvColumn("Id")]
    public string? Id { get; set; }

    [CsvColumn("udseende")]
    public string? Udseende { get; set; }

    [CsvColumn("musiker")]
    public string? Musiker { get; set; }

    [CsvColumn("indhold")]
    public string? Indhold { get; set; }

    [CsvColumn("instrument")]
    public string? Instrument { get; set; }

    [CsvColumn("årstal")]
    public string? Aarstal { get; set; }

    [CsvColumn("kasse")]
    public string? Kasse { get; set; }
}
