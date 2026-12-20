namespace CoffeeShopTestDb.ViewModels.Business
{
    public class MenuIngredientCostViewModel
    {
        public int RawItemId { get; set; }

        public string RawItemName { get; set; } = string.Empty;

        public string BaseUnit { get; set; } = string.Empty;

        public decimal RecipeQuantity { get; set; }

        public string RecipeUnit { get; set; } = string.Empty;

        public decimal ConversionFactor { get; set; }

        public decimal RequiredQuantity { get; set; }

        public decimal AvailableQuantity { get; set; }

        public decimal AvailableServings { get; set; }

        public decimal? IngredientCost { get; set; }

        public bool IsAvailable { get; set; }

        public string? Message { get; set; }
    }
}