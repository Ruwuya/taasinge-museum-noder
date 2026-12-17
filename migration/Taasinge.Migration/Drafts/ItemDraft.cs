namespace Taasinge.Migration.Drafts;

/// <summary>
/// A cleaned item, ready to be loaded into the database.
/// Every Access table is converted into this one shape, so the load step
/// does not need to know which table a row came from.
/// </summary>
/// <remarks>
/// Lookups (publisher, place, location, people) are kept as names here.
/// The load step finds or creates the matching rows and sets the foreign keys.
/// </remarks>
public class ItemDraft
{
    // Where the row came from (becomes legacy_record).
    public required string SourceTable { get; init; }
    public required string SourceId { get; init; }
    public required object RawRow { get; init; }

    // item columns
    public required string ItemType { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public string? Remarks { get; set; }
    public decimal? WidthMm { get; set; }
    public decimal? HeightMm { get; set; }
    public decimal? ThicknessMm { get; set; }
    public short? YearFrom { get; set; }
    public short? YearTo { get; set; }
    public string? DateNote { get; set; }
    public string? Edition { get; set; }
    public uint? PageCount { get; set; }
    public uint? SongCount { get; set; }
    public bool? HasChordSymbols { get; set; }
    public string? Notation { get; set; }
    public string? TocStatus { get; set; }
    public string? CatalogueName { get; set; }

    // Lookups, by name
    public string? PublisherName { get; set; }
    public string? PlaceName { get; set; }
    public string? LocationName { get; set; }

    /// <summary>location.kind: room, shelf or box. Only used when LocationName is set.</summary>
    public string? LocationKind { get; set; }

    /// <summary>The location that contains it, e.g. "Lager" for "Kasse 1".</summary>
    public string? LocationParentName { get; set; }

    // Junctions
    public List<PersonDraft> People { get; } = [];
    public List<LinkDraft> Links { get; } = [];

    /// <summary>Instruments and voice parts by name ("Sopran", "Klaver"); become item_instrument rows.</summary>
    public List<string> Instruments { get; } = [];
}

/// <summary>A person or organisation linked to an item, in a role ("udgiver", "donor"...).</summary>
/// <param name="Name">The raw Access text after cleaning; after NameNormaliser, one person's name.</param>
/// <param name="Role">role.name</param>
/// <param name="Kind">"person" or "organisation" (person.kind); null until mapped.</param>
/// <param name="PlaceName">Where the person is from (person.place_id).</param>
/// <param name="Note">Anything else from the text (person.note).</param>
public record PersonDraft(string Name, string Role, string? Kind = null, string? PlaceName = null, string? Note = null);

/// <summary>A link to a scan, table of contents or web page. Kind: scan, toc or external.</summary>
public record LinkDraft(string Url, string Kind);
