using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class OrderIngredientReservation
{
    public int ReservationId { get; set; }

    public int OrderItemId { get; set; }

    public int RawItemId { get; set; }

    // Purchased stock
    public int? SupplierDeliveryItemId { get; set; }

    // Internally produced stock
    public int? FinishedProductBatchId { get; set; }

    public decimal QuantityReserved { get; set; }

    public string Status { get; set; } = null!;

    public DateTime ReservedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public DateTime? ReleasedAt { get; set; }

    // Navigation properties

    public virtual OrderItem OrderItem
    { get; set; } = null!;

    public virtual RawItem RawItem
    { get; set; } = null!;

    public virtual SupplierDeliveryItem?
        SupplierDeliveryItem
    { get; set; }

    public virtual FinishedProductBatch?
        FinishedProductBatch
    { get; set; }
}