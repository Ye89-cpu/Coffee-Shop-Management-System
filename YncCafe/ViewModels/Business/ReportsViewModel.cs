namespace CoffeeShopTestDb.ViewModels.Business;

public sealed record DailyReport(DateTime Day, decimal Gross, decimal Refunds)
{
    public decimal Net => Gross - Refunds;
}
public sealed record MethodReport(string Method, decimal Gross, decimal Refunds, int Payments)
{
    public decimal Net => Gross - Refunds;
}
public sealed record RefundReport(int RefundId, int PaymentId, string Method, decimal Amount, DateTime Date);
public sealed record MenuReport(string Name, long Cups, decimal Gross);
public sealed record SupplierReport(string Name, int Deliveries, decimal Total);
public sealed record InventoryReport(string Name, string Unit, decimal Physical, decimal Batch,
    decimal Usable, decimal Reserved, decimal Reorder, bool Active)
{
    public decimal Available => Usable - Reserved;
    public bool Matched => Physical == Batch && Physical >= 0 && Available >= 0;
    public bool Low => Active && Available <= Reorder;
}
public sealed record ExpiryReport(string Item, string? Batch, string Unit, decimal Remaining, DateOnly Expiry, int Days);
public sealed record MenuProfit(int Id,string Name,long Units,decimal Sales,decimal? Refunds,decimal? Cost)
{
    public decimal? Net => Sales - Refunds;
    public decimal? Profit => Net - Cost;
    public decimal? Rate => Net > 0m ? Profit / Net : null;
}
public sealed record CollectionRow(int PaymentId,int OrderId,DateTime PaidAt,string Method,string? Provider,
    decimal Amount,decimal Refunds,decimal? Cost)
{
    public decimal? Profit => Amount - Refunds - Cost;
}
public sealed class ReportsViewModel
{
    public List<MenuProfit> Profits { get; init; } = new();
    public List<CollectionRow> Collections { get; init; } = new();
    public List<RefundReport> AllRefunds { get; init; } = new();
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public List<DailyReport> Days { get; init; } = new();
    public List<MethodReport> Methods { get; init; } = new();
    public List<MenuReport> Menus { get; init; } = new();
    public List<SupplierReport> Suppliers { get; init; } = new();
    public List<InventoryReport> Inventory { get; init; } = new();
    public List<ExpiryReport> Expiring { get; init; } = new();
    public int ExpiringCount { get; init; }
    public int ExpiredCount { get; init; }
    public int RefundCount { get; init; }
    public List<RefundReport> RecentRefunds { get; init; } = new();
    public decimal CohortRefunds { get; init; }
    public decimal? CohortCost { get; init; }
    public int MissingCostOrders { get; init; }
    public decimal Gross => Methods.Sum(x => x.Gross);
    public decimal Refunds => Methods.Sum(x => x.Refunds);
    public decimal Net => Gross - Refunds;
    public int PaidOrders => Methods.Sum(x => x.Payments);
    public decimal? Margin => Gross - CohortRefunds - CohortCost;
}
