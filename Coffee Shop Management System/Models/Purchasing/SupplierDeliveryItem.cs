namespace Coffee_Shop_Management_System.Models.Purchasing
{
    public class SupplierDeliveryItem
    {
        public int Id { get; set; }

        public int SupplierDeliveryId { get; set; }

        public int RawItemId { get; set; }

        public decimal LotQuantity { get; set; }      // 1000 (ml)

        public decimal PurchasePrice { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public SupplierDelivery? SupplierDelivery { get; set; }

        public RawItem? RawItem { get; set; }
    }
}