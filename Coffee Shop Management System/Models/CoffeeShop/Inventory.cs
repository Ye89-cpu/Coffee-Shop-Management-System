using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class Inventory
{
    public int InventoryId { get; set; }

    public int RawItemId { get; set; }

    public decimal QuantityOnHand { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;
}
