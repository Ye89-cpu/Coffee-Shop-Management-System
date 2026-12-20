using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business;

public class ProductionRecipeFormViewModel
{
    public int ProductionRecipeId { get; set; }

    [Required(ErrorMessage = "Recipe name is required.")]
    [StringLength(150)]
    [Display(Name = "Recipe Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Select a finished product.")]
    [Range(1, int.MaxValue)]
    [Display(Name = "Output Product")]
    public int? OutputRawItemId { get; set; }

    [Required(ErrorMessage = "Yield quantity is required.")]
    [Range(typeof(decimal),
        "0.001",
        "999999999999999.999")]
    [Display(Name = "Yield Quantity")]
    public decimal? YieldQuantity { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public List<ProductionIngredientInputViewModel>
        Ingredients
    { get; set; } = new();
}

public class ProductionIngredientInputViewModel
{
    public int? RawItemId { get; set; }

    public int? UnitConversionId { get; set; }

    [Range(typeof(decimal),
        "0.001",
        "999999999999999.999")]
    public decimal? Quantity { get; set; }
}