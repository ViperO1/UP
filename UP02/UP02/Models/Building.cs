using System;
using System.Collections.Generic;

namespace UP02.Models;

public partial class Building
{
    public int Id { get; set; }

    public string Number { get; set; } = null!;

    public virtual ICollection<PickupPoint> PickupPoints { get; set; } = new List<PickupPoint>();
}
