using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class ItemLink
{
    public uint Id { get; set; }

    public uint ItemId { get; set; }

    public string Url { get; set; } = null!;

    public string Kind { get; set; } = null!;

    public virtual Item Item { get; set; } = null!;
}
