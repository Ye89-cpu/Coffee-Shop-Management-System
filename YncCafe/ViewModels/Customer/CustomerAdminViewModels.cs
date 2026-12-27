namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerAdminRow
    {
        public int UserId { get; set; }

        public string FullName { get; set; }
            = string.Empty;

        public string Email { get; set; }
            = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? Age { get; set; }

        public string? Gender { get; set; }

        public bool HasPhoto { get; set; }

        public int CompletedOrders { get; set; }

        public decimal TotalSpent { get; set; }

        public DateTime? LastOrderAt { get; set; }

        public int ReviewCount { get; set; }

        public int CustomerSessionVersion { get; set; }
    }

    public class CustomerAdminIndexVM
    {
        public int TotalCustomers { get; set; }

        public int ActiveCustomers { get; set; }

        public int InactiveCustomers { get; set; }

        public int NewCustomers { get; set; }

        public int FilteredCount { get; set; }

        public string? Search { get; set; }

        public string? Status { get; set; }

        public string? Gender { get; set; }

        public string Sort { get; set; } = "newest";

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;

        public List<string> Genders { get; set; } = new();

        public List<CustomerAdminRow> Customers
        { get; set; } = new();

        public List<CustomerAdminRow> TopCustomers
        { get; set; } = new();
    }

    public class CustomerAdminOrderVM
    {
        public int OrderId { get; set; }

        public string OrderSource { get; set; }
            = string.Empty;

        public decimal TotalAmount { get; set; }

        public string Status { get; set; }
            = string.Empty;

        public DateTime OrderedAt { get; set; }
    }

    public class CustomerAdminRewardVM
    {
        public int LoyaltyTransactionId { get; set; }

        public int? OrderId { get; set; }

        public string TransactionType { get; set; }
            = string.Empty;

        public int CupChange { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CustomerAdminReviewVM
    {
        public int ReviewId { get; set; }

        public int OrderId { get; set; }

        public int Rating { get; set; }

        public string ReviewText { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public string? AdminReply { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CustomerAdminDetailsVM
    {
        public CustomerAdminRow Customer { get; set; }
            = new();

        public int TotalCupBalance { get; set; }

        public int CurrentStamps { get; set; }

        public int AvailableRewards { get; set; }

        public string Tab { get; set; } = "orders";

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;

        public List<CustomerAdminOrderVM> Orders
        { get; set; } = new();

        public List<CustomerAdminRewardVM> Rewards
        { get; set; } = new();

        public List<CustomerAdminReviewVM> Reviews
        { get; set; } = new();
    }
}