
using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class MenuAvailabilityService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly InventoryService _inventoryService;

        public MenuAvailabilityService(
            CoffeeShopBusinessDbContext context,
            InventoryService inventoryService)
        {
            _context = context;
            _inventoryService = inventoryService;
        }

        public async Task<MenuAvailabilityViewModel>
            EvaluateAsync(
                IReadOnlyList<MenuOrderLineInput> lines)
        {
            // =====================================
            // 1. READ CONSISTENT STOCK SNAPSHOT
            // =====================================

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var inventory =
                await _inventoryService.GetDashboardAsync();

            var menus = await _context.Menus
                .AsNoTracking()

                .Include(m => m.Recipe)
                .ThenInclude(r => r!.RecipeItems)
                .ThenInclude(i => i.RawItem)

                .Include(m => m.Recipe)
                .ThenInclude(r => r!.RecipeItems)
                .ThenInclude(i => i.UnitConversion)

                .AsSingleQuery()
                .OrderBy(m => m.Name)
                .ToListAsync();

            await transaction.CommitAsync();

            var stock = inventory.Items
                .ToDictionary(i => i.RawItemId);

            var result = new MenuAvailabilityViewModel();

            // MenuId -> RawItemId -> Quantity per cup
            var recipePlans =
                new Dictionary<int, Dictionary<int, decimal>>();

            // =====================================
            // 2. CALCULATE EACH MENU AVAILABILITY
            // =====================================

            foreach (var menu in menus)
            {
                var row = new MenuAvailabilityRowViewModel
                {
                    MenuId = menu.MenuId,
                    Name = menu.Name,
                    SellingPrice = menu.SellingPrice,
                    AvailableCups = 0
                };

                result.Menus.Add(row);

                // Admin disabled this menu
                if (!menu.IsAvailable)
                {
                    row.Status = "Disabled";
                    continue;
                }

                var recipe = menu.Recipe;

                if (recipe == null ||
                    recipe.RecipeItems.Count == 0)
                {
                    row.Status = "No Recipe";
                    continue;
                }

                // Current system uses one serving recipes
                if (recipe.YieldQuantity != 1m)
                {
                    row.Status = "Invalid Recipe Yield";
                    continue;
                }

                var requirements =
                    new Dictionary<int, decimal>();

                string? error = null;

                // =====================================
                // 3. CONVERT RECIPE INGREDIENTS
                // =====================================

                foreach (var ingredient in recipe.RecipeItems)
                {
                    int rawItemId = ingredient.RawItemId;

                    if (!stock.TryGetValue(
                            rawItemId, out var rawStock) ||
                        !rawStock.IsActive)
                    {
                        error = "Inactive or missing ingredient";
                        break;
                    }

                    if (rawStock.HasStockMismatch)
                    {
                        error = "Check Stock";
                        break;
                    }

                    decimal quantity = ingredient.Quantity;

                    if (quantity <= 0 ||
                        quantity > UnitConversionService.MaxQuantity ||
                        decimal.Round(quantity, 3) != quantity)
                    {
                        error = "Invalid Ingredient Quantity";
                        break;
                    }

                    decimal factor = 1m;

                    if (ingredient.UnitConversionId.HasValue)
                    {
                        var conversion =
                            ingredient.UnitConversion;

                        if (conversion == null ||
                            conversion.RawItemId != rawItemId ||
                            conversion.ToUnit != rawStock.BaseUnit)
                        {
                            error = "Invalid Unit Conversion";
                            break;
                        }

                        string? conversionError =
                            UnitConversionService.ValidateConversion(
                                conversion.FromUnit,
                                conversion.ToUnit,
                                conversion.Factor);

                        if (conversionError != null)
                        {
                            error = "Invalid Unit Conversion";
                            break;
                        }

                        factor = conversion.Factor;
                    }

                    decimal baseQuantity;

                    try
                    {
                        baseQuantity = quantity * factor;
                    }
                    catch (OverflowException)
                    {
                        error = "Invalid Converted Quantity";
                        break;
                    }

                    if (baseQuantity <= 0 ||
                        baseQuantity >
                            UnitConversionService.MaxQuantity ||
                        decimal.Round(baseQuantity, 3)
                            != baseQuantity)
                    {
                        error = "Invalid Converted Quantity";
                        break;
                    }

                    // Duplicate ingredients are not allowed
                    if (!requirements.TryAdd(
                            rawItemId, baseQuantity))
                    {
                        error = "Duplicate Recipe Ingredient";
                        break;
                    }
                }

                if (error != null)
                {
                    row.Status = error;
                    continue;
                }

                // =====================================
                // 4. FIND MAXIMUM AVAILABLE CUPS
                // =====================================

                int maxCups = int.MaxValue;

                var limitingIngredients =
                    new List<string>();

                foreach (var requirement in requirements)
                {
                    var rawStock = stock[requirement.Key];

                    decimal available =
                        Math.Max(0m, rawStock.AvailableStock);

                    decimal requiredPerCup =
                        requirement.Value;

                    decimal supportedCups =
                        decimal.Floor(
                            available / requiredPerCup);

                    int cups = (int)Math.Min(
                        int.MaxValue,
                        supportedCups);

                    if (cups < maxCups)
                    {
                        maxCups = cups;

                        limitingIngredients.Clear();

                        limitingIngredients.Add(
                            rawStock.Name);
                    }
                    else if (cups == maxCups)
                    {
                        limitingIngredients.Add(
                            rawStock.Name);
                    }
                }

                row.AvailableCups = maxCups;

                row.LimitingIngredient =
                    string.Join(", ", limitingIngredients);

                row.Status = maxCups > 0
                    ? "Available"
                    : "Out of Stock";

                recipePlans.Add(
                    menu.MenuId,
                    requirements);
            }

            // =====================================
            // 5. VALIDATE CUSTOMER ORDER QUANTITIES
            // =====================================

            result.HasSelection =
                lines.Any(l => l.Quantity > 0);

            if (lines.Any(l =>
                l.MenuId <= 0 ||
                l.Quantity < 0 ||
                l.Quantity > 1000))
            {
                result.Errors.Add(
                    "Invalid menu or order quantity.");

                return result;
            }

            var selectedLines = lines
                .Where(l => l.Quantity > 0)
                .ToList();

            if (selectedLines.Count == 0)
                return result;

            if (selectedLines.Count > 50)
            {
                result.Errors.Add(
                    "Too many menu selections.");

                return result;
            }

            if (selectedLines
                .GroupBy(l => l.MenuId)
                .Any(g => g.Count() > 1))
            {
                result.Errors.Add(
                    "Duplicate menu selections.");

                return result;
            }

            var menuLookup = result.Menus
                .ToDictionary(m => m.MenuId);

            var totalRequirements =
                new Dictionary<int, decimal>();

            // =====================================
            // 6. COMBINE ALL REQUIRED INGREDIENTS
            // =====================================

            foreach (var line in selectedLines)
            {
                if (!menuLookup.TryGetValue(
                        line.MenuId, out var menu))
                {
                    result.Errors.Add(
                        "Menu not found.");

                    continue;
                }

                if (!recipePlans.TryGetValue(
                        line.MenuId, out var plan))
                {
                    result.Errors.Add(
                        $"{menu.Name}: {menu.Status}");

                    continue;
                }

                foreach (var ingredient in plan)
                {
                    decimal requiredQuantity =
                        ingredient.Value * line.Quantity;

                    decimal existing =
                        totalRequirements.GetValueOrDefault(
                            ingredient.Key);

                    totalRequirements[ingredient.Key] =
                        existing + requiredQuantity;
                }
            }

            // =====================================
            // 7. CHECK TOTAL REQUIRED STOCK
            // =====================================

            foreach (var requirement in totalRequirements)
            {
                var rawStock = stock[requirement.Key];

                decimal available =
                    Math.Max(0m, rawStock.AvailableStock);

                decimal required = requirement.Value;

                if (required > available)
                {
                    decimal shortage =
                        required - available;

                    result.Errors.Add(
                        $"{rawStock.Name}: " +
                        $"Required {required:0.###} " +
                        $"{rawStock.BaseUnit}, " +
                        $"available {available:0.###} " +
                        $"{rawStock.BaseUnit}, " +
                        $"shortage {shortage:0.###} " +
                        $"{rawStock.BaseUnit}.");
                }
            }

            return result;
        }
    }
}
