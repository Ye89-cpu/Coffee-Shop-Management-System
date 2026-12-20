namespace CoffeeShopTestDb.Models.Business;

public class ProductionRecipeItem
{
    public int ProductionRecipeItemId { get; set; }

    public int ProductionRecipeId { get; set; }

    public int RawItemId { get; set; }

    public int? UnitConversionId { get; set; }

    public decimal Quantity { get; set; }

    public virtual ProductionRecipe ProductionRecipe
    { get; set; } = null!;

    public virtual RawItem RawItem
    { get; set; } = null!;

    public virtual UnitConversion? UnitConversion
    { get; set; }
}