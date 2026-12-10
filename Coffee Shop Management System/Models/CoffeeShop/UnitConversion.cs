using System;
using System.Collections.Generic;

namespace Coffee_Shop_Management_System.Models.CoffeeShop;

public partial class UnitConversion
{
    public int UnitConversionId { get; set; }

    public int RawItemId { get; set; }

    public string FromUnit { get; set; } = null!;

    public string ToUnit { get; set; } = null!;

    public decimal Factor { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual ICollection<RecipeItem> RecipeItems { get; set; } = new List<RecipeItem>();
}
