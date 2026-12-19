using System;
using System.Collections.Generic;

namespace CoffeeShopTestDb.Models.Business;

public partial class RecipeItem
{
    public int RecipeItemId { get; set; }

    public int RecipeId { get; set; }

    public int RawItemId { get; set; }

    public int? UnitConversionId { get; set; }

    public decimal Quantity { get; set; }

    public virtual RawItem RawItem { get; set; } = null!;

    public virtual Recipe Recipe { get; set; } = null!;

    public virtual UnitConversion? UnitConversion { get; set; }
}
