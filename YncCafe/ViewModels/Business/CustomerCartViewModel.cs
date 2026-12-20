
namespace CoffeeShopTestDb.ViewModels.Business
{
    public class CustomerCartRequest
    {
        public string Token { get; set; } = string.Empty;

        public Guid RequestId { get; set; }

        public List<CustomerCartLine> Lines
        { get; set; } = new();
    }

    public class CustomerCartLine
    {
        public int MenuId { get; set; }

        public int Quantity { get; set; }

        public int SizeId { get; set; }
        public List<int> ExtraIds { get; set; } = new();
        public decimal DisplayedUnitPrice { get; set; }
    }

    public class CustomerOrderReceipt
    {
        public int OrderId { get; set; }

        public Guid RequestId { get; set; }

        public string TableNumber { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public decimal TotalAmount { get; set; }

        public DateTime ReservedUntil { get; set; }
    }

    public class CustomerOrderTrackingViewModel
    {
        public int OrderId { get; set; }

        public Guid RequestId { get; set; }

        public string TableNumber { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public decimal TotalAmount { get; set; }

        public DateTime OrderedAt { get; set; }

        public DateTime? ReservedUntil { get; set; }

        public List<CustomerOrderTrackingLineViewModel> Items
        { get; set; } = new();
    }

    public class CustomerOrderTrackingLineViewModel
    {
        public string Name { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Subtotal { get; set; }
    }
}
