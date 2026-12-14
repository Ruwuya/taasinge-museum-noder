using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Taasinge.Migration.Loading;

/// <summary>
/// Turns a raw Access row (e.g. a SangbogRow) into the JSON stored in legacy_record.raw_row,
/// with the original Access column names: {"Bogtitel": "...", "Størrelse": "27 × 34", ...}.
/// </summary>
public static class LegacyJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        // Keep æøå and × readable in the database instead of æ escapes.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Serialize(object row)
    {
        var values = new Dictionary<string, string?>();

        foreach (PropertyInfo property in row.GetType().GetProperties())
        {
            // The Access column name is the text in [CsvColumn("...")] on the property.
            string? column = property.GetCustomAttributesData()
                .Where(a => a.AttributeType.Name == "CsvColumnAttribute")
                .Select(a => a.ConstructorArguments.FirstOrDefault().Value as string)
                .FirstOrDefault();

            values[column ?? property.Name] = property.GetValue(row) as string;
        }

        return JsonSerializer.Serialize(values, Options);
    }
}
