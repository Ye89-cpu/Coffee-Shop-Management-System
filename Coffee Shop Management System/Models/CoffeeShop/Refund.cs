using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class Refund
{
    public int? RequestedByUserId { get; set; }

    public int? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewNote { get; set; }

    public int? PayoutStartedByUserId { get; set; }

    public DateTime? PayoutStartedAt { get; set; }

    public string? PayoutReference { get; set; }

    public Guid? ClientRequestId { get; set; }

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
