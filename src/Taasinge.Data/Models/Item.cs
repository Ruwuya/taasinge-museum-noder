using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Item
{
    public uint Id { get; set; }

    public uint? ParentItemId { get; set; }

    public uint ItemTypeId { get; set; }

    public uint? LocationId { get; set; }

    public uint? PublisherId { get; set; }

    public uint? PublicationPlaceId { get; set; }

    public string Title { get; set; } = null!;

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

    public virtual ICollection<Item> InverseParentItem { get; set; } = new List<Item>();

    public virtual ICollection<ItemLink> ItemLinks { get; set; } = new List<ItemLink>();

    public virtual ICollection<ItemPerson> ItemPeople { get; set; } = new List<ItemPerson>();

    public virtual ItemType ItemType { get; set; } = null!;

    public virtual ICollection<LegacyRecord> LegacyRecords { get; set; } = new List<LegacyRecord>();

    public virtual Location? Location { get; set; }

    public virtual Item? ParentItem { get; set; }

    public virtual Place? PublicationPlace { get; set; }

    public virtual Publisher? Publisher { get; set; }

    public virtual ICollection<Instrument> Instruments { get; set; } = new List<Instrument>();
}
