using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business;

public class MenuReviewViewModel
{
    public int MenuId { get; set; }

    public string MenuName { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string RecipeName { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }

    public decimal SellingPrice { get; set; }

    public List<MenuReviewIngredientViewModel> Ingredients
    { get; set; } = new();

    public decimal TotalCost =>
        Ingredients.Sum(i => i.TotalCost);

    public decimal Margin =>
        SellingPrice - TotalCost;

    public decimal MarginPercentage =>
        SellingPrice > 0
            ? Margin / SellingPrice * 100
            : 0;
}

public class MenuReviewIngredientViewModel
{
    public string RawItemName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public string BaseUnit { get; set; } = string.Empty;

    public decimal UnitCost { get; set; }

    public decimal TotalCost =>
        Quantity * UnitCost;
}

public class MenuPublishViewModel
{
    public int MenuId { get; set; }

    [Range(typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Selling price must be greater than zero.")]
    public decimal SellingPrice { get; set; }
}