using Microsoft.EntityFrameworkCore;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

namespace CoffeeShopTestDb.Services.Business
{
    public class MenuCostService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly FefoStockService _fefoStockService;

        public MenuCostService(
            CoffeeShopBusinessDbContext context,
            FefoStockService fefoStockService)
        {
            _context = context;
            _fefoStockService = fefoStockService;
        }

        public async Task<MenuCostViewModel?> CalculateAsync(
            int menuId)
        {
            var menu = await _context.Set<Menu>()
                .AsNoTracking()
                .Include(m => m.LinkedRawItem)
                .FirstOrDefaultAsync(m => m.MenuId == menuId);

            if (menu == null)
                return null;

            var result = new MenuCostViewModel
            {
                MenuId = menu.MenuId,
                MenuName = menu.Name,
                MenuType = menu.MenuType,
                SellingPrice = menu.SellingPrice,
                LinkedRawItemId = menu.LinkedRawItemId,
                ProductName = menu.LinkedRawItem?.Name,
                BaseUnit = menu.LinkedRawItem?.BaseUnit,
                QuantityPerSale = menu.QuantityPerSale
            };

            if (menu.MenuType == MenuTypes.MadeToOrder)
            {
                return await CalculateRecipeCostAsync(result);
            }

            if (menu.MenuType != MenuTypes.FinishedProduct &&
                menu.MenuType != MenuTypes.PurchasedProduct)
            {
                result.Message = "Invalid menu type.";

                return result;
            }

            if (menu.LinkedRawItem == null ||
                !menu.LinkedRawItemId.HasValue)
            {
                result.Message =
                    "No inventory product is linked.";

                return result;
            }

            if (!menu.LinkedRawItem.IsActive ||
                !menu.LinkedRawItem.IsFinishedProduct)
            {
                result.Message =
                    "The linked product is inactive or invalid.";

                return result;
            }

            if (!menu.QuantityPerSale.HasValue ||
                menu.QuantityPerSale.Value <= 0)
            {
                result.Message =
                    "Invalid quantity per sale.";

                return result;
            }

            decimal quantityPerSale =
                menu.QuantityPerSale.Value;

            var allocation =
                await _fefoStockService.AllocateAsync(
                    menu.LinkedRawItemId.Value,
                    quantityPerSale);

            result.AvailableStock =
                allocation.AvailableQuantity;

            result.AvailableServings =
                Math.Floor(
                    result.AvailableStock / quantityPerSale);

            result.IsStockAvailable =
                allocation.IsSufficient;

            if (!allocation.IsSufficient)
            {
                result.Message =
                    "Insufficient available stock.";

                return result;
            }

            if (!allocation.Allocations.Any())
            {
                result.Message =
                    "No stock allocation was found.";

                return result;
            }

            result.CostPerSale =
                allocation.Allocations
                    .Sum(x => x.AllocationCost);

            if (result.IsLoss)
            {
                result.Message =
                    "Selling price is below the product cost.";
            }
            else if (result.SellingPrice <= 0)
            {
                result.Message =
                    "Selling price has not been configured.";
            }
            else
            {
                result.Message =
                    "Product cost calculated successfully.";
            }

            return result;
        }

        private async Task<MenuCostViewModel>
            CalculateRecipeCostAsync(MenuCostViewModel result)
        {
            var recipe = await _context.Set<Recipe>()
                .AsNoTracking()
                .Include(r => r.RecipeItems)
                    .ThenInclude(i => i.RawItem)
                .Include(r => r.RecipeItems)
                    .ThenInclude(i => i.UnitConversion)
                .AsSingleQuery()
                .FirstOrDefaultAsync(r =>
                    r.MenuId == result.MenuId);

            // Check recipe configuration
            if (recipe == null || recipe.RecipeItems.Count == 0)
            {
                result.Message =
                    "This menu has no configured recipe.";

                return result;
            }

            // Current menu recipes use one serving
            if (recipe.YieldQuantity != 1m)
            {
                result.Message =
                    "Invalid recipe yield. Expected one serving.";

                return result;
            }

            result.RecipeName = recipe.Name;

            result.RecipeYield = recipe.YieldQuantity;

            decimal totalCost = 0m;

            bool allAvailable = true;

            var processedItems = new HashSet<int>();

            foreach (var item in recipe.RecipeItems
                .OrderBy(x => x.RecipeItemId))
            {
                var rawItem = item.RawItem;

                if (rawItem == null || !rawItem.IsActive)
                {
                    result.Message =
                        "Recipe contains an inactive or missing ingredient.";

                    return result;
                }

                if (!processedItems.Add(item.RawItemId))
                {
                    result.Message =
                        $"Duplicate ingredient detected: {rawItem.Name}.";

                    return result;
                }

                decimal quantity = item.Quantity;

                if (quantity <= 0 ||
                    quantity > UnitConversionService.MaxQuantity ||
                    decimal.Round(quantity, 3) != quantity)
                {
                    result.Message =
                        $"Invalid recipe quantity for {rawItem.Name}.";

                    return result;
                }

                decimal factor = 1m;

                string recipeUnit = rawItem.BaseUnit;

                // Unit conversion
                if (item.UnitConversionId.HasValue)
                {
                    var conversion = item.UnitConversion;

                    if (conversion == null ||
                        conversion.RawItemId != item.RawItemId ||
                        conversion.ToUnit != rawItem.BaseUnit)
                    {
                        result.Message =
                            $"Invalid unit conversion for {rawItem.Name}.";

                        return result;
                    }

                    var conversionError =
                        UnitConversionService.ValidateConversion(
                            conversion.FromUnit,
                            conversion.ToUnit,
                            conversion.Factor);

                    if (conversionError != null)
                    {
                        result.Message =
                            $"{rawItem.Name}: {conversionError}";

                        return result;
                    }

                    factor = conversion.Factor;

                    recipeUnit = conversion.FromUnit;
                }

                decimal requiredQuantity;

                try
                {
                    requiredQuantity = quantity * factor;
                }
                catch (OverflowException)
                {
                    result.Message =
                        $"Quantity is too large for {rawItem.Name}.";

                    return result;
                }

                if (requiredQuantity <= 0 ||
                    requiredQuantity > UnitConversionService.MaxQuantity ||
                    decimal.Round(requiredQuantity, 3) != requiredQuantity)
                {
                    result.Message =
                        $"Invalid converted quantity for {rawItem.Name}.";

                    return result;
                }

                // FEFO allocation preview
                var allocation =
                    await _fefoStockService.AllocateAsync(
                        item.RawItemId,
                        requiredQuantity);

                bool available =
                    allocation.IsSufficient &&
                    allocation.Allocations.Any();

                var ingredient = new MenuIngredientCostViewModel
                {
                    RawItemId = item.RawItemId,

                    RawItemName = rawItem.Name,

                    BaseUnit = rawItem.BaseUnit,

                    RecipeQuantity = quantity,

                    RecipeUnit = recipeUnit,

                    ConversionFactor = factor,

                    RequiredQuantity = requiredQuantity,

                    AvailableQuantity = allocation.AvailableQuantity,

                    AvailableServings = available
                        ? Math.Floor(
                            allocation.AvailableQuantity /
                            requiredQuantity)
                        : 0m,

                    IsAvailable = available
                };

                if (available)
                {
                    decimal ingredientCost =
                        allocation.Allocations
                            .Sum(x => x.AllocationCost);

                    ingredient.IngredientCost = ingredientCost;

                    totalCost += ingredientCost;

                    ingredient.Message = "Available";
                }
                else
                {
                    allAvailable = false;

                    ingredient.IngredientCost = null;

                    ingredient.Message =
                        "Insufficient stock or invalid stock allocation.";
                }

                result.Ingredients.Add(ingredient);
            }

            // The ingredient with the lowest stock
            // determines maximum available servings.
            result.AvailableServings =
                result.Ingredients.Min(x => x.AvailableServings);

            result.IsStockAvailable = allAvailable;

            if (!allAvailable)
            {
                result.CostPerSale = null;

                result.Message =
                    "One or more ingredients are unavailable. " +
                    "A complete FEFO cost cannot be calculated.";

                return result;
            }

            result.CostPerSale = totalCost;

            if (result.SellingPrice <= 0)
            {
                result.Message =
                    "Recipe cost calculated. Selling price is not configured.";
            }
            else if (result.IsLoss)
            {
                result.Message =
                    "Selling price is below the recipe cost.";
            }
            else
            {
                result.Message =
                    "Recipe cost calculated successfully.";
            }

            return result;
        }
    }
}