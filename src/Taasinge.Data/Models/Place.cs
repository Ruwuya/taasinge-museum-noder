using System;
using System.Collections.Generic;

namespace Taasinge.Data.Models;

public partial class Place
{
    public uint Id { get; set; }

    public string Name { get; set; } = null!;

    public string? PostalCode { get; set; }

    public string? TopographyNo { get; set; }

    public virtual ICollection<Item> Items { get; set; } = new List<Item>();

    public virtual ICollection<Person> People { get; set; } = new List<Person>();
}
