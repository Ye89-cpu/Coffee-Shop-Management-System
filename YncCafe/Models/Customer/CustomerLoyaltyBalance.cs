using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Models.Customer
{
    [Keyless]
    public class CustomerLoyaltyBalance
    {
        public int UserId { get; set; }

        public string FullName { get; set; }
            = string.Empty;

        public int TotalCupBalance { get; set; }

        public int AvailableRewards { get; set; }

        public int CurrentStamps { get; set; }
    }
}