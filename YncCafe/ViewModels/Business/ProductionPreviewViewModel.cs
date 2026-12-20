using System;
using System.Collections.Generic;
using System.Linq;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class ProductionPreviewViewModel
    {
        public int ProductionRecipeId { get; set; }

        public string RecipeName { get; set; } = string.Empty;

        public int OutputRawItemId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string BaseUnit { get; set; } = string.Empty;

        public int BatchCount { get; set; }

        public decimal YieldPerBatch { get; set; }

        public decimal ExpectedQuantity { get; set; }

        public decimal ActualQuantity { get; set; }

        public decimal EstimatedTotalCost { get; set; }

        public decimal? AllocatedTotalCost { get; set; }

        public decimal? UnitCost { get; set; }

        public bool CanProduce =>
            Errors.Count == 0 &&
            Ingredients.Count > 0 &&
            Ingredients.All(x => x.IsSufficient) &&
            AllocatedTotalCost.HasValue &&
            UnitCost.HasValue;

        public List<string> Errors { get; set; } = new();

        public List<ProductionIngredientPreviewViewModel>
            Ingredients
        { get; set; } = new();
    }

    public class ProductionIngredientPreviewViewModel
    {
        public int RawItemId { get; set; }

        public string RawItemName { get; set; }
            = string.Empty;

        public string BaseUnit { get; set; }
            = string.Empty;

        public decimal RequiredQuantity { get; set; }

        public decimal AvailableQuantity { get; set; }

        public decimal ShortageQuantity =>
            Math.Max(
                0m,
                RequiredQuantity - AvailableQuantity
            );

        public decimal EstimatedCost { get; set; }

        public decimal? AllocatedCost { get; set; }

        public bool IsSufficient { get; set; }

        public string Message { get; set; }
            = string.Empty;

        public List<FefoBatchAllocationViewModel>
            Allocations
        { get; set; } = new();
    }
}