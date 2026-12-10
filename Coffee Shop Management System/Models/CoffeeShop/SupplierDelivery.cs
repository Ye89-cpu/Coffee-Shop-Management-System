using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class SupplierDelivery
{
    public int SupplierDeliveryId { get; set; }

    public int SupplierId { get; set; }

    public int RecordedByUserId { get; set; }

    public string DeliveredByName { get; set; } = null!;

    public DateTime DeliveredAt { get; set; }

    public string? Notes { get; set; }

    public virtual Supplier Supplier { get; set; } = null!;

    public virtual ICollection<SupplierDeliveryItem> SupplierDeliveryItems { get; set; } = new List<SupplierDeliveryItem>();
}
