namespace CoffeeShopTestDb.ViewModels.Business;

public sealed record ProductionSummaryRow(string Number, DateTime Produced, string Product,
    string Unit, decimal Expected, decimal Actual, decimal Remaining, decimal Estimate,
    decimal Cost, decimal UnitCost, DateOnly Expiry);

public sealed record BalanceRow(string Item, string Unit, decimal Physical, decimal Supplier,
    decimal Production, decimal Expired, decimal Reserved, decimal Available, bool Mismatch, bool Active)
{
    public decimal Difference => Physical - Supplier - Production;
    public bool NeedsReview => Mismatch || Difference != 0 || (Active &&
        Physical - Expired - Reserved != Available);
}

public sealed record OrderMovement(string Item, string Source, string Type, decimal Change,
    string Unit, decimal? UnitCost, decimal Before, decimal After)
{
    public decimal? Cost => -Change * UnitCost;
}
public sealed record OrderAudit(int Id, string Status, decimal Total, List<OrderMovement> Lines,
    bool CompleteLedger)
{
    public decimal? RecordedCost => CompleteLedger ? Lines.Sum(x => x.Cost) : null;
}
public sealed record OperationsViewModel(ReportsViewModel Sales, List<ProductionSummaryRow> Batches,
    List<BalanceRow> Stock, int? RequestedOrder, OrderAudit? Audit);
