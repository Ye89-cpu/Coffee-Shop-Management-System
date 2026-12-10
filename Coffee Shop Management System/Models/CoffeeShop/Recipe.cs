using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class Recipe
{
    public int RecipeId { get; set; }

    public int MenuId { get; set; }

    public string Name { get; set; } = null!;

    public decimal YieldQuantity { get; set; }

    public virtual Menu Menu { get; set; } = null!;

    public virtual ICollection<RecipeItem> RecipeItems { get; set; } = new List<RecipeItem>();
}
