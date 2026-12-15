namespace Coffee_Shop_Management_System.Models.Purchasing
{
    public class Supplier
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? Address { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<SupplierDelivery> Deliveries { get; set; } = new List<SupplierDelivery>();
    }
}