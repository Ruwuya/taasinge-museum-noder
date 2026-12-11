using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Person
{
    public uint Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Kind { get; set; }

    public uint? PlaceId { get; set; }

    public string? Note { get; set; }

    public virtual ICollection<ItemPerson> ItemPeople { get; set; } = new List<ItemPerson>();

    public virtual Place? Place { get; set; }
}
