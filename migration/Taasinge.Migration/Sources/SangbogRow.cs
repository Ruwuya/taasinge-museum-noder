using CsvHelper;

namespace Taasinge.Migration.Sources;

[CsvRecord]
public partial class SangbogRow
{
    [CsvColumn("Id")]
    public string? Id { get; set; }

    [CsvColumn("Bogtitel")]
    public string? Bogtitel { get; set; }

    [CsvColumn("Størrelse")]
    public string? Stoerrelse { get; set; }

    [CsvColumn("Udgave")]
    public string? Udgave { get; set; }

    [CsvColumn("Udgivere")]
    public string? Udgivere { get; set; }

    [CsvColumn("Ved")]
    public string? Ved { get; set; }

    [CsvColumn("Forlag/trykkeri")]
    public string? ForlagTrykkeri { get; set; }

    [CsvColumn("By")]
    public string? By { get; set; }

    [CsvColumn("Årstal")]
    public string? Aarstal { get; set; }

    [CsvColumn("Antal sider")]
    public string? AntalSider { get; set; }

    [CsvColumn("Antal sange")]
    public string? AntalSange { get; set; }

    [CsvColumn("Indholdsfortegnelse")]
    public string? Indholdsfortegnelse { get; set; }

    [CsvColumn("becifringer")]
    public string? Becifringer { get; set; }

    [CsvColumn("Noder")]
    public string? Noder { get; set; }

    [CsvColumn("Bemærkninger")]
    public string? Bemaerkninger { get; set; }

    [CsvColumn("Andet_indhold")]
    public string? AndetIndhold { get; set; }

    [CsvColumn("Donator")]
    public string? Donator { get; set; }

    [CsvColumn("Placering")]
    public string? Placering { get; set; }
}