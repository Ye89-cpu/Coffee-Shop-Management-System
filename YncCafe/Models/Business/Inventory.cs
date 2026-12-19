using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class Inventory
{
    public int InventoryId { get; set; }

    public int RawItemId { get; set; }

    public decimal QuantityOnHand { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;
}
