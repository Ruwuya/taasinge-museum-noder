using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Location
{
    public uint Id { get; set; }

    public uint? ParentLocationId { get; set; }

    public string Name { get; set; } = null!;

    public string? Kind { get; set; }

    public virtual ICollection<Location> InverseParentLocation { get; set; } = new List<Location>();

    public virtual ICollection<Item> Items { get; set; } = new List<Item>();

    public virtual Location? ParentLocation { get; set; }
}
