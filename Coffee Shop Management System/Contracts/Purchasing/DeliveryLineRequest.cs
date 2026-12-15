namespace Coffee_Shop_Management_System.Contracts.Purchasing
{
    public class DeliveryLineRequest
    {
        public int RawItemId { get; set; }

        public decimal LotQuantity { get; set; }

        public decimal PurchasePrice { get; set; }

        public DateTime? ExpiryDate { get; set; }
    }
}