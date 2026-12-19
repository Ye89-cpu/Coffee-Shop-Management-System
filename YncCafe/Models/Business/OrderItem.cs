using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class OrderItem
{
    public int OrderItemId { get; set; }

    public int OrderId { get; set; }

    public int MenuId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal? Subtotal { get; set; }

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual Menu Menu { get; set; } = null!;

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<OrderIngredientReservation> OrderIngredientReservations { get; set; } = new List<OrderIngredientReservation>();
}
