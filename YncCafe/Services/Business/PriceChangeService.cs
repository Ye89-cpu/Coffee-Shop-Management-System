
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class PriceChangeService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public PriceChangeService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        public const decimal AlertThreshold = 5m;

        // Calculate price change percentage
        public static decimal? CalculateChangePercent(
            decimal oldCost,
            decimal newCost)
        {
            if (oldCost == 0)
                return null;

            return ((newCost - oldCost) / oldCost) * 100m;
        }

        // Check whether an alert is required
        public static bool RequiresAlert(
            decimal oldCost,
            decimal newCost)
        {
            if (oldCost == newCost)
                return false;

            if (oldCost == 0)
                return true;

            return Math.Abs(newCost - oldCost)
                >= oldCost * AlertThreshold / 100m;
        }

        // Detect supplier cost changes
        public async Task<bool> DetectPriceChangeAsync(
            RawItem rawItem,
            int supplierId,
            decimal newUnitCost,
            CancellationToken cancellationToken = default)
        {
            decimal oldUnitCost = rawItem.UnitCost;

            // No price change
            if (oldUnitCost == newUnitCost)
                return false;

            // Check newly added pending records
            bool localExists = _context.PriceChanges.Local
                .Any(p =>
                    p.RawItemId == rawItem.RawItemId &&
                    p.SupplierId == supplierId &&
                    p.OldUnitCost == oldUnitCost &&
                    p.NewUnitCost == newUnitCost &&
                    p.Status == "Pending");

            if (localExists)
                return false;

            // Prevent duplicate pending requests
            bool pendingExists =
                await _context.PriceChanges
                    .AnyAsync(p =>
                        p.RawItemId == rawItem.RawItemId &&
                        p.SupplierId == supplierId &&
                        p.OldUnitCost == oldUnitCost &&
                        p.NewUnitCost == newUnitCost &&
                        p.Status == "Pending",
                        cancellationToken);

            if (pendingExists)
                return false;

            var priceChange = new PriceChange
            {
                RawItemId = rawItem.RawItemId,

                SupplierId = supplierId,

                OldUnitCost = oldUnitCost,

                NewUnitCost = newUnitCost,

                Status = "Pending",

                RecordedAt = DateTime.Now
            };

            _context.PriceChanges.Add(priceChange);

            return true;
        }
    }
}
