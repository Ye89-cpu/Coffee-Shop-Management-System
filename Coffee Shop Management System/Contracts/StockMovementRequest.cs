namespace Coffee_Shop_Management_System.Features.Inventory.Contracts
{
    public class StockMovementRequest
    {
        public int RawItemId { get; set; }

        public decimal Quantity { get; set; }

        public string TransactionType { get; set; } = string.Empty;

        public int? SupplierDeliveryItemId { get; set; }

        public int? OrderId { get; set; }

        public int? OrderItemId { get; set; }

        public int? RefundId { get; set; }

        public int? UserId { get; set; }

        public decimal? UnitCost { get; set; }

        public string? Notes { get; set; }
    }
}