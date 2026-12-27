using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class Order
{
    public int OrderId { get; set; }

    public Guid? ClientRequestId { get; set; }
    public int? CreatedByUserId { get; set; }

    public int? CustomerUserId { get; set; }

    public int? CafeTableId { get; set; }

    public DateTime OrderedAt { get; set; }

    public string Status { get; set; } = null!;

    public decimal TotalAmount { get; set; }

    public string OrderSource { get; set; } = null!;

    public virtual CafeTable? CafeTable { get; set; }

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
