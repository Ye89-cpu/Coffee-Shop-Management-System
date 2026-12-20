
namespace CoffeeShopTestDb.ViewModels.Business
{
    public class InventoryDashboardViewModel
    {
        public int TotalRawItems { get; set; }

        public int InStockCount { get; set; }

        public int LowStockCount { get; set; }

        public int OutOfStockCount { get; set; }

        public int ExpiringSoonCount { get; set; }

        public int ExpiredBatchCount { get; set; }

        public int StockMismatchCount { get; set; }

        public List<InventoryRowViewModel> Items
        { get; set; } = new();

        public List<InventoryBatchViewModel> Batches
        { get; set; } = new();
    }

    public class InventoryRowViewModel
    {
        public int RawItemId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string BaseUnit { get; set; } = string.Empty;

        public decimal PhysicalStock { get; set; }

        public decimal ExpiredStock { get; set; }

        public decimal ReservedStock { get; set; }

        public decimal AvailableStock { get; set; }

        public decimal ReorderLevel { get; set; }
        public bool IsFinishedProduct { get; set; }

        public decimal SupplierStock { get; set; }

        public decimal ProductionStock { get; set; }

        public bool IsActive { get; set; }

        public bool HasStockMismatch { get; set; }

        public string StockStatus
        {
            get
            {
                if (!IsActive)
                    return "Inactive";

                if (HasStockMismatch)
                    return "Check Stock";

                if (AvailableStock <= 0)
                    return "Out of Stock";

                if (AvailableStock <= ReorderLevel)
                    return "Low Stock";

                return "In Stock";
            }
        }
    }

    public class InventoryBatchViewModel
    {
        public int? SupplierDeliveryItemId { get; set; }

        public int? FinishedProductBatchId { get; set; }

        public string StockSource =>
            FinishedProductBatchId.HasValue
                ? "Production"
                : "Supplier";

        public string RawItemName { get; set; } = string.Empty;

        public string BatchNumber { get; set; } = string.Empty;

        public string BaseUnit { get; set; } = string.Empty;

        public decimal QuantityReceived { get; set; }

        public decimal QuantityRemaining { get; set; }

        public DateOnly? ExpiryDate { get; set; }

        public int? DaysRemaining { get; set; }

        public string ExpiryStatus { get; set; } = string.Empty;
    }
}
