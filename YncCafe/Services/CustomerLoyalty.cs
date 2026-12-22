namespace CoffeeShopTestDb.Services
{
    public class LoyaltyService
    {
        public int CalculatePoints(decimal amount)
        {
            if (amount <= 0)
                return 0;

            return (int)Math.Floor(amount / 1000m);
        }

        public decimal CalculateDiscount(int points)
        {
            if (points < 10)
                return 0;

            int redeemableGroups = points / 10;

            return redeemableGroups * 1000m;
        }
    }
}