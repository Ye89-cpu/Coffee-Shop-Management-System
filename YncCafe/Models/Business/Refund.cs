using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class Refund
{
    public int RefundId { get; set; }

    public int PaymentId { get; set; }

    public int ProcessedByUserId { get; set; }

    public decimal Amount { get; set; }

    public string Reason { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime RequestedAt { get; set; }

    public DateTime? RefundedAt { get; set; }

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual Payment Payment { get; set; } = null!;
}
