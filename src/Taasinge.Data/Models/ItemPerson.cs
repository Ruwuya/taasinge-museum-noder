using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class ItemPerson
{
    public uint ItemId { get; set; }

    public uint PersonId { get; set; }

    public uint RoleId { get; set; }

    public virtual Item Item { get; set; } = null!;

    public virtual Person Person { get; set; } = null!;

    public virtual Role Role { get; set; } = null!;
}
