using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class RawItem
{
    public int RawItemId { get; set; }

    public int RawItemTypeId { get; set; }

    public string Name { get; set; } = null!;

    public string BaseUnit { get; set; } = null!;

    public decimal UnitCost { get; set; }

    public decimal ReorderLevel { get; set; }

    public bool IsFinishedProduct { get; set; }
    public bool IsActive { get; set; }

    public virtual Inventory? Inventory { get; set; }

    public virtual ICollection<InventoryTransaction> InventoryTransactions { get; set; } = new List<InventoryTransaction>();

    public virtual ICollection<OrderIngredientReservation> OrderIngredientReservations { get; set; } = new List<OrderIngredientReservation>();

    public virtual ICollection<PriceChange> PriceChanges { get; set; } = new List<PriceChange>();

    public virtual RawItemType RawItemType { get; set; } = null!;

    public virtual ICollection<RecipeItem> RecipeItems { get; set; } = new List<RecipeItem>();

    public virtual ICollection<SupplierDeliveryItem> SupplierDeliveryItems { get; set; } = new List<SupplierDeliveryItem>();

    public virtual ICollection<UnitConversion> UnitConversions { get; set; } = new List<UnitConversion>();
    // Menus linked directly to this inventory item

    public virtual ICollection<Menu> LinkedMenus
    { get; set; } = new List<Menu>();
}
