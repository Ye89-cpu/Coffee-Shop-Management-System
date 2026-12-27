namespace CoffeeShopTestDb.ViewModels.Customer
{
    public class CustomerAccountViewModel
    {
        public int UserId { get; set; }

        public string FullName { get; set; }
            = string.Empty;

        public string Email { get; set; }
            = string.Empty;

        public int Age { get; set; }

        public string Gender { get; set; }
            = string.Empty;

        public bool HasPhoto { get; set; }

        public DateTime CreatedAt { get; set; }

        public int TotalCupBalance { get; set; }

        public int AvailableRewards { get; set; }

        public int CurrentStamps { get; set; }

        public int CupsRemaining =>
            TotalCupBalance < 0
                ? 20 - TotalCupBalance
                : 20 - CurrentStamps;

        public int ProgressPercentage =>
            CurrentStamps * 100 / 20;
    }
}