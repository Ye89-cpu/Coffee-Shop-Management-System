namespace CoffeeShopTestDb.ViewModels.Business
{
    public class MenuCostViewModel
    {
        public int MenuId { get; set; }

        public string MenuName { get; set; } = string.Empty;

        public string MenuType { get; set; } = string.Empty;

        public decimal SellingPrice { get; set; }

        public int? LinkedRawItemId { get; set; }

        public string? ProductName { get; set; }

        public string? BaseUnit { get; set; }

        public decimal? QuantityPerSale { get; set; }

        public decimal AvailableStock { get; set; }

        public decimal AvailableServings { get; set; }

        public decimal? CostPerSale { get; set; }

        public bool IsStockAvailable { get; set; }

        public string? Message { get; set; }

        public bool HasCost => CostPerSale.HasValue;

        public decimal? GrossProfit =>
            HasCost
                ? SellingPrice - CostPerSale
                : null;

        public decimal? ProfitMargin =>
            SellingPrice > 0 && GrossProfit.HasValue
                ? Math.Round(
                    GrossProfit.Value / SellingPrice * 100,
                    2,
                    MidpointRounding.AwayFromZero)
                : null;

        public string ProfitStatus
        {
            get
            {
                if (!HasCost)
                    return "Cost Unavailable";

                if (SellingPrice <= 0)
                    return "Price Not Set";

                if (GrossProfit > 0)
                    return "Profitable";

                if (GrossProfit == 0)
                    return "Break Even";

                return "Loss";
            }
        }

        public string ProfitBadgeClass =>
            ProfitStatus switch
            {
                "Profitable" => "bg-success",
                "Break Even" => "bg-warning text-dark",
                "Loss" => "bg-danger",
                "Price Not Set" => "bg-info text-dark",
                _ => "bg-secondary"
            };

        public bool IsLoss =>
            ProfitStatus == "Loss";
        public string? RecipeName { get; set; }

        public decimal RecipeYield { get; set; }

        public List<MenuIngredientCostViewModel> Ingredients
        { get; set; } = new();

        public bool HasRecipe =>
            Ingredients.Count > 0;

        public int TotalIngredients =>
            Ingredients.Count;

        public int InsufficientIngredients =>
            Ingredients.Count(x => !x.IsAvailable);
        public decimal? CalculateMinimumPrice(
    decimal targetMargin)
        {
            if (!CostPerSale.HasValue ||
                CostPerSale.Value <= 0 ||
                targetMargin < 0 ||
                targetMargin >= 100)
            {
                return null;
            }

            return CostPerSale.Value /
                (1m - targetMargin / 100m);
        }

        public decimal? CalculateSuggestedPrice(
            decimal targetMargin)
        {
            var minimumPrice =
                CalculateMinimumPrice(targetMargin);

            if (!minimumPrice.HasValue)
                return null;

            return Math.Ceiling(
                minimumPrice.Value / 100m) * 100m;
        }

        public decimal? CalculateExpectedProfit(
            decimal targetMargin)
        {
            var suggestedPrice =
                CalculateSuggestedPrice(targetMargin);

            if (!suggestedPrice.HasValue ||
                !CostPerSale.HasValue)
            {
                return null;
            }

            return suggestedPrice.Value - CostPerSale.Value;
        }

        public decimal? CalculateExpectedMargin(
            decimal targetMargin)
        {
            var suggestedPrice =
                CalculateSuggestedPrice(targetMargin);

            if (!suggestedPrice.HasValue ||
                suggestedPrice.Value <= 0 ||
                !CostPerSale.HasValue)
            {
                return null;
            }

            return Math.Round(
                (suggestedPrice.Value - CostPerSale.Value)
                / suggestedPrice.Value * 100m,
                2,
                MidpointRounding.AwayFromZero);
        }
    }

}