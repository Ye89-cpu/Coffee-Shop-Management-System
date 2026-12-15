namespace Coffee_Shop_Management_System.Features.Inventory.Contracts
{
    public class StockBalanceResult
    {
        public int RawItemId { get; set; }

        public string RawItemName { get; set; } = string.Empty;

        public decimal QuantityOnHand { get; set; }

        public decimal ReservedQuantity { get; set; }

        public decimal AvailableQuantity { get; set; }
    }
}