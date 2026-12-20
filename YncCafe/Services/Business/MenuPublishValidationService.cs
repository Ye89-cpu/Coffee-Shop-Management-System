using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

namespace CoffeeShopTestDb.Services.Business;

public sealed class MenuPublishValidationService
{
    private readonly MenuCostService _costs;

    private readonly FefoStockService _fefo;
    public MenuPublishValidationService(MenuCostService costs, FefoStockService fefo)
    {
        _costs = costs;
        _fefo = fefo;
    }

    // Pass the database entity with MenuCategory, LinkedRawItem and Recipe.RecipeItems loaded.
    public async Task<MenuPublishValidationViewModel> CheckAsync(Menu menu, decimal price)
    {
        var review = new MenuPublishValidationViewModel
        {
            MenuId = menu.MenuId, MenuName = menu.Name, MenuType = menu.MenuType,
            SellingPrice = price, IsPublished = menu.IsAvailable,
            CategoryName = menu.MenuCategory?.Name ?? "Uncategorized",
            HasCategory = menu.MenuCategory != null,
            HasValidPrice = price > 0m && price <= 9999999999999999.99m &&
                            decimal.Round(price, 2) == price,
            HasRecipe = menu.Recipe != null,
            HasIngredients = menu.Recipe?.RecipeItems.Count > 0,
            HasLinkedProduct = menu.LinkedRawItem is { IsActive: true, IsFinishedProduct: true },
            HasValidQuantity = menu.QuantityPerSale is decimal q && q > 0 &&
                q <= UnitConversionService.MaxQuantity && decimal.Round(q, 3) == q &&
                (!string.Equals(menu.LinkedRawItem?.BaseUnit, "pcs",
                    StringComparison.OrdinalIgnoreCase) || q % 1m == 0)
        };

        var errors = review.Errors;
        if (string.IsNullOrWhiteSpace(menu.Name)) errors.Add("Enter a menu name.");
        if (!review.HasCategory) errors.Add("Choose a category in Edit Menu.");
        // Price can be corrected directly in Review. CanPublish also checks HasValidPrice.
        bool recipe = menu.MenuType == MenuTypes.MadeToOrder;
        if (recipe)
        {
            if (menu.LinkedRawItemId != null || menu.QuantityPerSale != null)
                errors.Add("Remove the linked stock settings from this recipe menu.");
            if (!review.HasIngredients || menu.Recipe?.YieldQuantity != 1m)
                errors.Add("Configure a one-serving recipe with at least one ingredient.");
        }
        else if (menu.MenuType == MenuTypes.FinishedProduct ||
                 menu.MenuType == MenuTypes.PurchasedProduct)
        {
            if (!review.HasLinkedProduct) errors.Add("Link an active finished or purchased product.");
            if (!review.HasValidQuantity) errors.Add("Check the quantity per sale. Pieces must be whole.");
            if (review.HasRecipe) errors.Add("A linked product cannot also use a menu recipe.");
            if (!review.HasLinkedProduct || !review.HasValidQuantity || review.HasRecipe) return review;
        }
        else
        {
            errors.Add("Unknown menu type.");
            return review;
        }

        // Reuse the same conversion, active item and FEFO checks as Cost Review.
        var cost = await _costs.CalculateAsync(menu.MenuId);
        review.Cost = cost;
        if (cost == null || cost.MenuType != menu.MenuType)
        {
            errors.Add("Menu changed. Reload this review.");
            return review;
        }
        if (recipe && (!cost.HasRecipe || !review.HasIngredients ||
            cost.Ingredients.Count != menu.Recipe!.RecipeItems.Count ||
            cost.Ingredients.Select(i => i.RawItemId).Distinct().Count() != cost.Ingredients.Count ||
            cost.Ingredients.Any(i => i.RequiredQuantity <= 0)))
        {
            errors.Add(cost.Message ?? "Check ingredient quantities and unit conversions.");
            return review;
        }
        if (!cost.HasCost || !cost.IsStockAvailable)
        {
            if (recipe)
            {
                var missing = cost.Ingredients.Where(i => !i.IsAvailable).ToList();
                if (missing.Count == 0) errors.Add("Could not verify the recipe cost.");
                foreach (var item in missing)
                {
                    // The cost service merges all failures. Only a confirmed shortage is overridable.
                    var check = await _fefo.AllocateAsync(item.RawItemId, item.RequiredQuantity);
                    if (!check.IsSufficient && check.AvailableQuantity >= 0 &&
                        check.AvailableQuantity < item.RequiredQuantity &&
                        check.Message?.StartsWith("Insufficient stock", StringComparison.OrdinalIgnoreCase) == true)
                        review.Warnings.Add($"{item.RawItemName} has insufficient stock. Full cost unavailable.");
                    else
                        errors.Add($"Recheck FEFO allocation for {item.RawItemName}. {check.Message}");
                }
            }
            else
            {
                var allocation = await _fefo.AllocateAsync(menu.LinkedRawItemId!.Value, menu.QuantityPerSale!.Value);
                if (!allocation.IsSufficient && allocation.AvailableQuantity >= 0 &&
                    allocation.AvailableQuantity < menu.QuantityPerSale.Value &&
                    allocation.Message?.StartsWith("Insufficient stock", StringComparison.OrdinalIgnoreCase) == true)
                    review.Warnings.Add("Insufficient stock. Customers will see Sold Out until more stock arrives.");
                else
                    errors.Add("Verify linked product stock and reservations before publishing.");
            }
        }
        else if (review.IsLoss)
            review.Warnings.Add("This price is below the current FEFO cost.");
        return review;
    }
}
