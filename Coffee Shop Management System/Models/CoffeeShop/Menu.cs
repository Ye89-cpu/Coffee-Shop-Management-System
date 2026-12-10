using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class Menu
{
    public int MenuId { get; set; }

    public string Name { get; set; } = null!;

    public decimal SellingPrice { get; set; }

    public bool IsAvailable { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Recipe? Recipe { get; set; }
}
