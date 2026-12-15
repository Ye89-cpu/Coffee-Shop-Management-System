using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class SupplierDeliveryItem
{
    public int SupplierDeliveryItemId { get; set; }

    public int SupplierDeliveryId { get; set; }

    public int RawItemId { get; set; }

    public string? BatchNumber { get; set; }

    public decimal QuantityReceived { get; set; }

    public decimal QuantityRemaining { get; set; }

    public decimal UnitCost { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public decimal? LineTotal { get; set; }

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual ICollection<OrderIngredientReservation> OrderIngredientReservations { get; set; } = new List<OrderIngredientReservation>();

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual SupplierDelivery SupplierDelivery { get; set; } = null!;
}
