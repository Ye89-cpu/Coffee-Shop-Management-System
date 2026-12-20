using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class Menu
{
    public int MenuId { get; set; }

    public string Name { get; set; } = null!;

    public decimal SellingPrice { get; set; }
    // ==========================================
    // Menu stock configuration
    // ==========================================

    public string MenuType { get; set; }
        = MenuTypes.MadeToOrder;

    public int? LinkedRawItemId { get; set; }

    public decimal? QuantityPerSale { get; set; }

    public virtual RawItem? LinkedRawItem
    { get; set; }

    public bool IsAvailable { get; set; }
    public int? MenuCategoryId { get; set; }

    public string? Description { get; set; }

    public virtual MenuCategory? MenuCategory { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Recipe? Recipe { get; set; }
}
