using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Role
{
    public uint Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<ItemPerson> ItemPeople { get; set; } = new List<ItemPerson>();
}
