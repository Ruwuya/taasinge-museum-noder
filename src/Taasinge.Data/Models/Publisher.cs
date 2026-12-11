using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Publisher
{
    public uint Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Item> Items { get; set; } = new List<Item>();
}
