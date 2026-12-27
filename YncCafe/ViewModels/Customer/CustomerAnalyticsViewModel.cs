namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerAnalyticsViewModel
    {
        public int TotalCustomers { get; set; }

        public int ActiveCustomers { get; set; }

        public int InactiveCustomers { get; set; }

        public int NewCustomers { get; set; }

        public int PurchasingCustomers { get; set; }

        public int RepeatCustomers { get; set; }

        public int CompletedOrders { get; set; }

        public decimal TotalOrderValue { get; set; }

        public decimal AverageOrderValue { get; set; }

        public int TotalFavourites { get; set; }

        public int TotalReviews { get; set; }

        public int ApprovedReviews { get; set; }

        public int PendingReviews { get; set; }

        public decimal AverageRating { get; set; }

        public int EarnedStamps { get; set; }

        public int RedeemedRewards { get; set; }

        public decimal RepeatCustomerRate =>
            PurchasingCustomers == 0
                ? 0
                : Math.Round(
                    (decimal)RepeatCustomers
                    / PurchasingCustomers * 100, 1);

        public List<CustomerMonthlyAnalytics>
            MonthlyData
        { get; set; } = new();

        public List<CustomerAnalyticsChartItem>
            FavouriteMenus
        { get; set; } = new();

        public List<CustomerAnalyticsChartItem>
            Ratings
        { get; set; } = new();

        public List<CustomerAnalyticsChartItem>
            Genders
        { get; set; } = new();

        public List<CustomerAnalyticsTopCustomer>
            TopCustomers
        { get; set; } = new();

        public DateTime GeneratedAt { get; set; }
            = DateTime.Now;
    }

    public class CustomerMonthlyAnalytics
    {
        public string Month { get; set; }
            = string.Empty;

        public int NewCustomers { get; set; }

        public int CompletedOrders { get; set; }

        public decimal OrderValue { get; set; }
    }

    public class CustomerAnalyticsChartItem
    {
        public string Label { get; set; }
            = string.Empty;

        public int Value { get; set; }
    }

    public class CustomerAnalyticsTopCustomer
    {
        public int UserId { get; set; }

        public string FullName { get; set; }
            = string.Empty;

        public int CompletedOrders { get; set; }

        public decimal TotalSpent { get; set; }

        public DateTime LastPurchase { get; set; }
    }

    public class CustomerAnalyticsLoyaltyRow
    {
        public string TransactionType { get; set; }
            = string.Empty;

        public int TotalCupChange { get; set; }
    }
}