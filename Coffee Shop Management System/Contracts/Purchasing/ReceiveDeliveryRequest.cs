namespace Coffee_Shop_Management_System.Contracts.Purchasing
{
    public class ReceiveDeliveryRequest
    {
        public int SupplierId { get; set; }

        public DateTime DeliveryDate { get; set; } = DateTime.UtcNow;

        public string? ReferenceNumber { get; set; }

        public List<DeliveryLineRequest> Lines { get; set; } = new();
    }
}