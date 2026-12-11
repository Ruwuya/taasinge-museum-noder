using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class LegacyRecord
{
    public uint Id { get; set; }

    public string SourceTable { get; set; } = null!;

    public string SourceId { get; set; } = null!;

    public uint? ItemId { get; set; }

    public string RawRow { get; set; } = null!;

    public virtual Item? Item { get; set; }
}
