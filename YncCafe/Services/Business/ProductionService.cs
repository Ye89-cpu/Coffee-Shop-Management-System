using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;
using CoffeeShopTestDb.Models.Business;
using System.Data;

namespace CoffeeShopTestDb.Services.Business
{
    public partial class ProductionService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly UnitConversionService _unitService;

        private readonly FefoStockService _fefoService;

        private const decimal MaxQuantity =
            999999999999999.999m;

        private const decimal MaxTotalCost =
            999999999999999999.99999m;

        private const decimal MaxUnitCost =
            99999999999999999.999999m;

        public ProductionService(
            CoffeeShopBusinessDbContext context,
            UnitConversionService unitService,
            FefoStockService fefoService)
        {
            _context = context;
            _unitService = unitService;
            _fefoService = fefoService;
        }

        // ==========================================
        // Production Preview
        // ==========================================

        public async Task<ProductionPreviewViewModel>
            PreviewAsync(
                int productionRecipeId,
                int batchCount,
                decimal? actualQuantity = null)
        {
            var result = new ProductionPreviewViewModel
            {
                ProductionRecipeId = productionRecipeId,
                BatchCount = batchCount
            };

            // ==========================================
            // 1. Validate input
            // ==========================================

            if (productionRecipeId <= 0)
            {
                result.Errors.Add(
                    "Please select a production recipe.");

                return result;
            }

            if (batchCount <= 0)
            {
                result.Errors.Add(
                    "Batch count must be greater than zero.");

                return result;
            }

            // ==========================================
            // 2. Load production recipe
            // ==========================================

            var recipe = await _context.ProductionRecipes
                .AsNoTracking()
                .Include(r => r.OutputRawItem)
                .Include(r => r.ProductionRecipeItems)
                    .ThenInclude(i => i.RawItem)
                .FirstOrDefaultAsync(r =>
                    r.ProductionRecipeId == productionRecipeId);

            if (recipe == null)
            {
                result.Errors.Add(
                    "Production recipe not found.");

                return result;
            }

            if (!recipe.IsActive)
            {
                result.Errors.Add(
                    "Production recipe is inactive.");

                return result;
            }

            // ==========================================
            // 3. Validate finished product
            // ==========================================

            var product = recipe.OutputRawItem;

            if (product == null ||
                !product.IsActive ||
                !product.IsFinishedProduct)
            {
                result.Errors.Add(
                    "Finished product is invalid or inactive.");

                return result;
            }

            if (recipe.YieldQuantity <= 0)
            {
                result.Errors.Add(
                    "Invalid recipe yield quantity.");

                return result;
            }

            if (!recipe.ProductionRecipeItems.Any())
            {
                result.Errors.Add(
                    "Production recipe has no ingredients.");

                return result;
            }

            result.RecipeName = recipe.Name;

            result.OutputRawItemId = product.RawItemId;

            result.ProductName = product.Name;

            result.BaseUnit = product.BaseUnit;

            result.YieldPerBatch = recipe.YieldQuantity;

            // ==========================================
            // 4. Calculate expected output
            // ==========================================

            result.ExpectedQuantity =
                recipe.YieldQuantity * batchCount;

            if (result.ExpectedQuantity > MaxQuantity)
            {
                result.Errors.Add(
                    "Expected quantity exceeds inventory limits.");

                return result;
            }

            result.ActualQuantity =
                actualQuantity ?? result.ExpectedQuantity;

            if (result.ActualQuantity <= 0 ||
                result.ActualQuantity > MaxQuantity ||
                decimal.Round(result.ActualQuantity, 3)
                    != result.ActualQuantity)
            {
                result.Errors.Add(
                    "Enter a positive actual quantity " +
                    "with up to 3 decimal places.");

                return result;
            }

            // Pieces must be whole numbers

            if (string.Equals(
                    product.BaseUnit,
                    "pcs",
                    StringComparison.OrdinalIgnoreCase)
                &&
                (result.ActualQuantity % 1m != 0 ||
                 recipe.YieldQuantity % 1m != 0))
            {
                result.Errors.Add(
                    "Finished product pieces must be whole numbers.");

                return result;
            }

            // ==========================================
            // 5. Validate duplicate ingredients
            // ==========================================

            bool duplicateIngredients =
                recipe.ProductionRecipeItems
                    .GroupBy(i => i.RawItemId)
                    .Any(g => g.Count() > 1);

            if (duplicateIngredients)
            {
                result.Errors.Add(
                    "Duplicate ingredients found in recipe.");

                return result;
            }

            decimal estimatedTotal = 0m;

            decimal allocatedTotal = 0m;

            // ==========================================
            // 6. Check ingredient stock
            // ==========================================

            foreach (var item in recipe.ProductionRecipeItems
                         .OrderBy(i => i.RawItemId))
            {
                var rawItem = item.RawItem;

                if (rawItem == null ||
                    !rawItem.IsActive)
                {
                    result.Errors.Add(
                        $"Raw item ID {item.RawItemId} " +
                        "is missing or inactive.");

                    continue;
                }

                if (rawItem.IsFinishedProduct)
                {
                    result.Errors.Add(
                        $"{rawItem.Name} cannot be used " +
                        "as a raw material.");

                    continue;
                }

                if (rawItem.RawItemId == product.RawItemId)
                {
                    result.Errors.Add(
                        "Output product cannot be " +
                        "its own ingredient.");

                    continue;
                }

                if (rawItem.UnitCost < 0)
                {
                    result.Errors.Add(
                        $"{rawItem.Name} has an invalid unit cost.");

                    continue;
                }

                try
                {
                    // ======================================
                    // 7. Convert quantity into base unit
                    // ======================================

                    decimal quantityPerBatch =
                        await _unitService.ConvertToBaseAsync(
                            item.RawItemId,
                            item.UnitConversionId,
                            item.Quantity);

                    decimal requiredQuantity =
                        quantityPerBatch * batchCount;

                    if (requiredQuantity <= 0 ||
                        requiredQuantity > MaxQuantity)
                    {
                        result.Errors.Add(
                            $"{rawItem.Name} quantity " +
                            "exceeds inventory limits.");

                        continue;
                    }

                    if (string.Equals(
                            rawItem.BaseUnit,
                            "pcs",
                            StringComparison.OrdinalIgnoreCase)
                        && quantityPerBatch % 1m != 0)
                    {
                        result.Errors.Add(
                            $"{rawItem.Name} must use whole pieces.");

                        continue;
                    }

                    // ======================================
                    // 8. Estimated cost
                    // ======================================

                    decimal estimatedCost =
                        requiredQuantity * rawItem.UnitCost;

                    if (estimatedCost > MaxTotalCost ||
                        estimatedTotal + estimatedCost > MaxTotalCost)
                    {
                        result.Errors.Add(
                            "Estimated production cost " +
                            "exceeds database limits.");

                        return result;
                    }

                    estimatedTotal += estimatedCost;

                    // ======================================
                    // 9. FEFO allocation
                    // ======================================

                    var allocation =
                        await _fefoService.AllocateAsync(
                            rawItem.RawItemId,
                            requiredQuantity);

                    var ingredient =
                        new ProductionIngredientPreviewViewModel
                        {
                            RawItemId = rawItem.RawItemId,

                            RawItemName = rawItem.Name,

                            BaseUnit = rawItem.BaseUnit,

                            RequiredQuantity = requiredQuantity,

                            AvailableQuantity =
                                allocation.AvailableQuantity,

                            EstimatedCost = estimatedCost,

                            IsSufficient =
                                allocation.IsSufficient,

                            Message = allocation.Message,

                            Allocations = allocation.Allocations
                        };

                    result.Ingredients.Add(ingredient);

                    if (!allocation.IsSufficient)
                    {
                        result.Errors.Add(
                            $"{rawItem.Name}: {allocation.Message}");

                        continue;
                    }

                    // Validate FEFO allocation result

                    if (allocation.Allocations.Any(a =>
                            a.AllocatedQuantity <= 0 ||
                            a.UnitCost < 0)
                        ||
                        allocation.Allocations.Sum(
                            a => a.AllocatedQuantity)
                            != requiredQuantity)
                    {
                        ingredient.IsSufficient = false;

                        result.Errors.Add(
                            $"{rawItem.Name}: Invalid FEFO allocation.");

                        continue;
                    }

                    // ======================================
                    // 10. Calculate allocated batch cost
                    // ======================================

                    decimal allocatedCost =
                        allocation.Allocations.Sum(a =>
                            a.AllocationCost);

                    if (allocatedCost > MaxTotalCost ||
                        allocatedTotal + allocatedCost > MaxTotalCost)
                    {
                        result.Errors.Add(
                            "Allocated production cost " +
                            "exceeds database limits.");

                        return result;
                    }

                    ingredient.AllocatedCost = allocatedCost;

                    allocatedTotal += allocatedCost;
                }
                catch (InvalidOperationException ex)
                {
                    result.Errors.Add(
                        $"{rawItem.Name}: {ex.Message}");
                }
                catch (OverflowException)
                {
                    result.Errors.Add(
                        $"{rawItem.Name}: Quantity or cost " +
                        "exceeds supported limits.");
                }
            }

            // ==========================================
            // 11. Production summary
            // ==========================================

            result.EstimatedTotalCost = estimatedTotal;

            if (result.Errors.Count > 0 ||
                result.Ingredients.Count !=
                    recipe.ProductionRecipeItems.Count)
            {
                return result;
            }

            result.AllocatedTotalCost = allocatedTotal;

            decimal unitCost = decimal.Round(
                allocatedTotal / result.ActualQuantity,
                6,
                MidpointRounding.AwayFromZero);

            if (unitCost > MaxUnitCost)
            {
                result.Errors.Add(
                    "Finished product unit cost " +
                    "exceeds database limits.");

                return result;
            }

            result.UnitCost = unitCost;

            return result;
        }
    }
}