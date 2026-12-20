namespace CoffeeShopTestDb.ViewModels.Business;

public class MenuPublishValidationViewModel
{
    public int MenuId { get; set; }
    public string MenuName { get; set; } = "";
    public string MenuType { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public decimal SellingPrice { get; set; }
    public bool IsPublished { get; set; }
    public bool HasCategory { get; set; }
    public bool HasValidPrice { get; set; }
    public bool HasRecipe { get; set; }
    public bool HasIngredients { get; set; }
    public bool HasLinkedProduct { get; set; }
    public bool HasValidQuantity { get; set; }
    public MenuCostViewModel? Cost { get; set; }
    public bool IsStockAvailable => Cost?.IsStockAvailable == true;
    public decimal AvailableServings => Cost?.AvailableServings ?? 0m;
    public decimal? CostPerSale => Cost?.CostPerSale;
    public decimal? GrossProfit => SellingPrice - CostPerSale;
    public decimal? ProfitMargin => SellingPrice > 0 ? GrossProfit / SellingPrice * 100m : null;
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
    public string PriceKey => SellingPrice.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);
    public string CostKey => CostPerSale?.ToString("G29", System.Globalization.CultureInfo.InvariantCulture) ?? "unknown";
    public bool CanPublish => HasValidPrice && Errors.Count == 0;
    public bool HasWarnings => Warnings.Count > 0;
    public bool IsLoss => GrossProfit < 0 && HasValidPrice;
    public string ValidationStatus => !CanPublish ? "Not ready" :
        HasWarnings ? "Review warnings" : "Ready to publish";
    public string StatusBadgeClass => !CanPublish ? "bg-danger" :
        HasWarnings ? "bg-warning text-dark" : "bg-success";
}
