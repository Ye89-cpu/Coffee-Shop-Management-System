
using CoffeeShopTestDb.Models.Business;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class InventoryHistoryViewModel
    {
        public string? Search { get; set; }

        public string? Type { get; set; }

        public List<InventoryTransaction> Transactions
        { get; set; } = new();

        public Dictionary<int, string> StaffNames
        { get; set; } = new();

        public string[] TransactionTypes { get; set; } =
        {
            "StockReceived",
            "ProductionIn",
            "ProductionOut",
            "OrderConsumption",
            "ManualAdjustment",
            "Waste",
            "Expired",
            "CustomerReturn",
            "RefundRestock"
        };
    }
}
