using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class CafeTable
{
    public int CafeTableId { get; set; }

    public string TableNumber { get; set; } = null!;

    public string Qrtoken { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
