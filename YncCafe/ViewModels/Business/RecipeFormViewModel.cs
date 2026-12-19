
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class RecipeFormViewModel
    {
        public int MenuId { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Recipe Name")]
        public string Name { get; set; } = string.Empty;

        public List<RecipeIngredientInputViewModel> Ingredients
        { get; set; } = new();
    }

    public class RecipeIngredientInputViewModel
    {
        public int? RawItemId { get; set; }

        public int? UnitConversionId { get; set; }

        [Range(typeof(decimal),
            "0.001", "999999999999999.999")]
        public decimal? Quantity { get; set; }
    }
}
