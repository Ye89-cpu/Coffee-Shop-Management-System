namespace Coffee_Shop_Management_System.Models.Purchasing
{
    public class RawItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty; // Fresh Milk

        public string Unit { get; set; } = string.Empty; // ml, g, pcs

        public decimal CurrentPrice { get; set; }

        public int RawItemTypeId { get; set; }

        public RawItemType? RawItemType { get; set; }

        public ICollection<SupplierDeliveryItem> DeliveryItems { get; set; } = new List<SupplierDeliveryItem>();
    }
}