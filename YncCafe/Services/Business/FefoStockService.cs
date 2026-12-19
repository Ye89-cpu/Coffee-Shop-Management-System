
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class FefoStockService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public FefoStockService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        public async Task<FefoAllocationViewModel>
            AllocateAsync(
                int rawItemId,
                decimal requiredQuantity)
        {
            var result = new FefoAllocationViewModel
            {
                RawItemId = rawItemId,
                RequiredQuantity = requiredQuantity
            };

            // Validate requested quantity
            if (requiredQuantity <= 0 ||
                requiredQuantity > 999999999999999.999m ||
                decimal.Round(requiredQuantity, 3) != requiredQuantity)
            {
                result.Message =
                    "Enter a positive quantity with up to 3 decimal places.";

                return result;
            }

            var now = DateTime.Now;

            var today = DateOnly.FromDateTime(now);

            // Load raw item, inventory, batches
            // and active reservations
            var rawItem = await _context.RawItems
                .AsNoTracking()
                .Include(r => r.Inventory)
                .Include(r => r.SupplierDeliveryItems)
                .ThenInclude(b => b.OrderIngredientReservations
                    .Where(r =>
                        r.Status == "Reserved" &&
                        (!r.ExpiresAt.HasValue ||
                         r.ExpiresAt.Value > now)))
                .AsSingleQuery()
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == rawItemId);

            if (rawItem == null)
            {
                result.Message = "Raw item not found.";
                return result;
            }

            result.RawItemName = rawItem.Name;
            result.BaseUnit = rawItem.BaseUnit;

            if (!rawItem.IsActive)
            {
                result.Message = "Raw item is inactive.";
                return result;
            }

            // Verify inventory and batch balances
            decimal physicalStock =
                rawItem.Inventory?.QuantityOnHand ?? 0m;

            decimal batchTotal =
                rawItem.SupplierDeliveryItems
                    .Sum(b => b.QuantityRemaining);

            if (physicalStock != batchTotal ||
                physicalStock < 0 ||
                rawItem.SupplierDeliveryItems
                    .Any(b => b.QuantityRemaining < 0))
            {
                result.Message =
                    "Stock mismatch detected. Check inventory.";

                return result;
            }

            // Validate reservation balances
            foreach (var batch in rawItem.SupplierDeliveryItems)
            {
                decimal reserved =
                    batch.OrderIngredientReservations
                        .Sum(r => r.QuantityReserved);

                if (reserved > batch.QuantityRemaining ||
                    batch.OrderIngredientReservations.Any(r =>
                        r.QuantityReserved <= 0 ||
                        r.RawItemId != rawItemId))
                {
                    result.Message =
                        "Invalid batch reservation balance.";

                    return result;
                }
            }

            // Select eligible batches using FEFO
            var eligibleBatches =
                rawItem.SupplierDeliveryItems

                .Where(b =>
                    b.QuantityRemaining > 0 &&
                    (!b.ExpiryDate.HasValue ||
                     b.ExpiryDate.Value >= today))

                .OrderBy(b =>
                    b.ExpiryDate ?? DateOnly.MaxValue)

                .ThenBy(b => b.SupplierDeliveryItemId)

                .ToList();

            // Calculate available stock
            result.AvailableQuantity =
                eligibleBatches.Sum(b =>
                    b.QuantityRemaining -
                    b.OrderIngredientReservations
                        .Sum(r => r.QuantityReserved));

            // Reject insufficient stock
            if (result.AvailableQuantity < requiredQuantity)
            {
                result.Message =
                    $"Insufficient stock. Available: " +
                    $"{result.AvailableQuantity:0.###} " +
                    rawItem.BaseUnit;

                return result;
            }

            decimal quantityNeeded = requiredQuantity;

            // Allocate from earliest expiry first
            foreach (var batch in eligibleBatches)
            {
                if (quantityNeeded <= 0)
                    break;

                decimal reserved =
                    batch.OrderIngredientReservations
                        .Sum(r => r.QuantityReserved);

                decimal batchAvailable =
                    batch.QuantityRemaining - reserved;

                if (batchAvailable <= 0)
                    continue;

                decimal allocateQuantity =
                    Math.Min(
                        quantityNeeded,
                        batchAvailable
                    );

                result.Allocations.Add(
                    new FefoBatchAllocationViewModel
                    {
                        SupplierDeliveryItemId =
                            batch.SupplierDeliveryItemId,

                        BatchNumber =
                            batch.BatchNumber ?? "-",

                        ExpiryDate =
                            batch.ExpiryDate,

                        QuantityBefore =
                            batch.QuantityRemaining,

                        ReservedQuantity =
                            reserved,

                        AllocatedQuantity =
                            allocateQuantity,

                        UnitCost =
                            batch.UnitCost
                    }
                );

                quantityNeeded -= allocateQuantity;
            }

            result.IsSufficient = quantityNeeded == 0;

            if (!result.IsSufficient)
            {
                result.Allocations.Clear();
                result.Message = "Unable to allocate stock.";
                return result;
            }

            result.Message =
                "FEFO allocation calculated successfully.";

            return result;
        }
    }
}
