using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class InventoryTransaction
{
    public int InventoryTransactionId { get; set; }

    public int RawItemId { get; set; }

    public int? SupplierDeliveryItemId { get; set; }

    public int? ProductionBatchId { get; set; }

    public int? FinishedProductBatchId { get; set; }

    public int? OrderId { get; set; }

    public int? OrderItemId { get; set; }

    public int? RefundId { get; set; }

    public int? UserId { get; set; }

    public string TransactionType { get; set; } = null!;

    public decimal QuantityChange { get; set; }

    public decimal TotalQuantityBefore { get; set; }

    public decimal TotalQuantityAfter { get; set; }

    public decimal? BatchQuantityBefore { get; set; }

    public decimal? BatchQuantityAfter { get; set; }

    public decimal? UnitCost { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Order? Order { get; set; }

    public virtual OrderItem? OrderItem { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual Refund? Refund { get; set; }

    public virtual SupplierDeliveryItem? SupplierDeliveryItem { get; set; }
    public virtual ProductionBatch? ProductionBatch
    { get; set; }

    public virtual FinishedProductBatch? FinishedProductBatch
    { get; set; }
}
