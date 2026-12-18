namespace Coffee_Shop_Management_System.Models.Purchasing
{
    public class SupplierDelivery
    {
        public int Id { get; set; }

        public int SupplierId { get; set; }

        public DateTime DeliveryDate { get; set; } = DateTime.UtcNow;

        public string? ReferenceNumber { get; set; }

        public decimal TotalAmount { get; set; }

        public Supplier? Supplier { get; set; }

        public ICollection<SupplierDeliveryItem> Items { get; set; } = new List<SupplierDeliveryItem>();
    }
}