namespace CoffeeShopTestDb.ViewModels.Business;

public sealed record CostCheckRow(int BatchId, string Batch, string Product, decimal Used,
    decimal Original, decimal Produced, decimal Remaining, decimal? Trial, decimal? OrderQuantity,
    decimal? TrialOrderCost, decimal? BatchBasisCost);

public sealed class CostCheckViewModel
{
    public int? DeliveryItemId { get; set; }
    public int? OrderId { get; set; }
    public decimal? TrialTotal { get; set; }
    public string? Item { get; set; }
    public string Unit { get; set; } = "";
    public decimal Received { get; set; }
    public decimal RecordedRate { get; set; }
    public decimal? TrialRate => Received > 0 ? TrialTotal / Received : null;
    public decimal? OrderTotal { get; set; }
    public decimal? LedgerCost { get; set; }
    public List<CostCheckRow> Rows { get; } = new();
}
