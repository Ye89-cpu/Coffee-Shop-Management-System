using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class Supplier
{
    public int SupplierId { get; set; }

    public string Name { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<PriceChange> PriceChanges { get; set; } = new List<PriceChange>();

    public virtual ICollection<SupplierDelivery> SupplierDeliveries { get; set; } = new List<SupplierDelivery>();
}
