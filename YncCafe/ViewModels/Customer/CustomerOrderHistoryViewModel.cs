namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerOrderHistoryViewModel
    {
        public int OrderId { get; set; }

        public DateTime OrderedAt { get; set; }

        public string Status { get; set; }
            = string.Empty;

        public string OrderSource { get; set; }
            = string.Empty;

        public decimal TotalAmount { get; set; }

        public List<CustomerOrderLineViewModel> Items
        { get; set; } = new();
    }

    public class CustomerOrderLineViewModel
    {
        public string MenuName { get; set; }
            = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Subtotal =>
            Quantity * UnitPrice;
    }
}