using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class FefoStockService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private const decimal MaxQuantity =
            999999999999999.999m;

        public FefoStockService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // Unified FEFO stock allocation
        // ==========================================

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

            // ==========================================
            // 1. Validate requested quantity
            // ==========================================

            if (rawItemId <= 0)
            {
                result.Message = "Invalid raw item.";

                return result;
            }

            if (requiredQuantity <= 0 ||
                requiredQuantity > MaxQuantity ||
                decimal.Round(requiredQuantity, 3)
                    != requiredQuantity)
            {
                result.Message =
                    "Enter a positive quantity with " +
                    "up to 3 decimal places.";

                return result;
            }

            var now = DateTime.Now;

            var today = DateOnly.FromDateTime(now);

            // ==========================================
            // 2. Load raw item and physical inventory
            // ==========================================

            var rawItem = await _context.RawItems
                .AsNoTracking()
                .Where(r => r.RawItemId == rawItemId)
                .Select(r => new
                {
                    r.RawItemId,
                    r.Name,
                    r.BaseUnit,
                    r.IsActive,
                    r.IsFinishedProduct,

                    PhysicalStock = r.Inventory == null
                        ? 0m
                        : r.Inventory.QuantityOnHand
                })
                .SingleOrDefaultAsync();

            if (rawItem == null)
            {
                result.Message = "Raw item not found.";

                return result;
            }

            result.RawItemName = rawItem.Name;

            result.BaseUnit = rawItem.BaseUnit;

            result.PhysicalQuantity =
                rawItem.PhysicalStock;

            if (!rawItem.IsActive)
            {
                result.Message = "Raw item is inactive.";

                return result;
            }

            if (string.Equals(
                    rawItem.BaseUnit,
                    "pcs",
                    StringComparison.OrdinalIgnoreCase)
                && requiredQuantity % 1m != 0)
            {
                result.Message =
                    "Pieces must be whole numbers.";

                return result;
            }

            // ==========================================
            // 3. Load supplier stock batches
            // ==========================================

            var supplierBatches =
                await _context.SupplierDeliveryItems
                    .AsNoTracking()
                    .Where(b => b.RawItemId == rawItemId)
                    .Select(b =>
                        new FefoBatchAllocationViewModel
                        {
                            SupplierDeliveryItemId =
                                b.SupplierDeliveryItemId,

                            FinishedProductBatchId = null,

                            BatchNumber =
                                b.BatchNumber ?? "-",

                            ExpiryDate = b.ExpiryDate,

                            QuantityBefore =
                                b.QuantityRemaining,

                            UnitCost = b.UnitCost,

                            ReservedQuantity =
                                b.OrderIngredientReservations
                                    .Where(r =>
                                        r.Status == "Reserved" &&
                                        (
                                            r.ExpiresAt == null ||
                                            r.ExpiresAt > now
                                        ))
                                    .Sum(r =>
                                        (decimal?)r.QuantityReserved)
                                    ?? 0m
                        })
                    .ToListAsync();

            // ==========================================
            // 4. Load finished product stock batches
            // ==========================================

            var productionRows =
                await _context.FinishedProductBatches
                    .AsNoTracking()
                    .Where(b => b.RawItemId == rawItemId)
                    .Select(b => new
                    {
                        b.FinishedProductBatchId,
                        b.RawItemId,
                        b.QuantityProduced,
                        b.QuantityRemaining,
                        b.UnitCost,
                        b.ExpiryDate,

                        b.ProductionBatch.BatchNumber,

                        b.ProductionBatch.Status,

                        b.ProductionBatch.OutputRawItemId,

                        ReservedQuantity =
                            b.OrderIngredientReservations
                                .Where(r =>
                                    r.Status == "Reserved" &&
                                    (
                                        r.ExpiresAt == null ||
                                        r.ExpiresAt > now
                                    ))
                                .Sum(r =>
                                    (decimal?)r.QuantityReserved)
                                ?? 0m
                    })
                    .ToListAsync();

            // ==========================================
            // 5. Validate production batch consistency
            // ==========================================

            if (productionRows.Any(b =>
                    b.OutputRawItemId != rawItemId ||
                    b.QuantityRemaining < 0 ||
                    b.QuantityRemaining > b.QuantityProduced))
            {
                result.Message =
                    "Invalid finished product batch data.";

                return result;
            }

            if (productionRows.Any(b =>
                    b.Status != "Completed" &&
                    (
                        b.QuantityRemaining != 0 ||
                        b.ReservedQuantity != 0
                    )))
            {
                result.Message =
                    "An inactive production batch still " +
                    "contains stock or reservations.";

                return result;
            }

            if (!rawItem.IsFinishedProduct &&
                productionRows.Any(b =>
                    b.QuantityRemaining > 0))
            {
                result.Message =
                    "A raw material contains finished " +
                    "product stock. Check item configuration.";

                return result;
            }

            var productionBatches = productionRows
                .Where(b => b.Status == "Completed")
                .Select(b =>
                    new FefoBatchAllocationViewModel
                    {
                        SupplierDeliveryItemId = null,

                        FinishedProductBatchId =
                            b.FinishedProductBatchId,

                        BatchNumber = b.BatchNumber,

                        ExpiryDate = b.ExpiryDate,

                        QuantityBefore =
                            b.QuantityRemaining,

                        UnitCost = b.UnitCost,

                        ReservedQuantity =
                            b.ReservedQuantity
                    })
                .ToList();

            // ==========================================
            // 6. Combine both stock sources
            // ==========================================

            var allBatches = supplierBatches
                .Concat(productionBatches)
                .ToList();

            result.SupplierStock =
                supplierBatches.Sum(b =>
                    b.QuantityBefore);

            result.ProductionStock =
                productionBatches.Sum(b =>
                    b.QuantityBefore);

            decimal batchTotal =
                result.SupplierStock +
                result.ProductionStock;

            // ==========================================
            // 7. Verify inventory balance
            // ==========================================

            if (rawItem.PhysicalStock < 0 ||
                rawItem.PhysicalStock != batchTotal)
            {
                result.Message =
                    $"Stock mismatch. Inventory: " +
                    $"{rawItem.PhysicalStock:0.###}, " +
                    $"Batch total: {batchTotal:0.###}.";

                return result;
            }

            // ==========================================
            // 8. Validate batch quantities
            // ==========================================

            foreach (var batch in allBatches)
            {
                if (batch.QuantityBefore < 0 ||
                    batch.UnitCost < 0)
                {
                    result.Message =
                        "Invalid stock quantity or unit cost.";

                    return result;
                }

                if (batch.ReservedQuantity < 0 ||
                    batch.ReservedQuantity >
                        batch.QuantityBefore)
                {
                    result.Message =
                        $"Invalid reservation balance for " +
                        $"batch {batch.BatchNumber}.";

                    return result;
                }

                if (string.Equals(
                        rawItem.BaseUnit,
                        "pcs",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    (
                        batch.QuantityBefore % 1m != 0 ||
                        batch.ReservedQuantity % 1m != 0
                    ))
                {
                    result.Message =
                        "Fractional stock found for a piece-based item.";

                    return result;
                }
            }

            // ==========================================
            // 9. Calculate expired stock
            // ==========================================

            result.ExpiredQuantity =
                allBatches
                    .Where(b =>
                        b.ExpiryDate.HasValue &&
                        b.ExpiryDate.Value < today)
                    .Sum(b => b.QuantityBefore);

            // ==========================================
            // 10. Select eligible stock using FEFO
            // ==========================================

            var eligibleBatches = allBatches

                .Where(b =>
                    b.QuantityBefore > 0 &&
                    (
                        !b.ExpiryDate.HasValue ||
                        b.ExpiryDate.Value >= today
                    ))

                .OrderBy(b => !b.ExpiryDate.HasValue)

                .ThenBy(b => b.ExpiryDate)

                .ThenBy(b => b.FinishedProductBatchId.HasValue)

                .ThenBy(b =>
                    b.SupplierDeliveryItemId ??
                    b.FinishedProductBatchId)

                .ToList();

            // ==========================================
            // 11. Calculate available stock
            // ==========================================

            result.ReservedQuantity =
                eligibleBatches.Sum(b =>
                    b.ReservedQuantity);

            result.AvailableQuantity =
                eligibleBatches.Sum(b =>
                    b.AvailableQuantity);

            // ==========================================
            // 12. Insufficient stock
            // ==========================================

            if (result.AvailableQuantity <
                requiredQuantity)
            {
                result.Message =
                    $"Insufficient stock. Available: " +
                    $"{result.AvailableQuantity:0.###} " +
                    $"{rawItem.BaseUnit}.";

                return result;
            }

            // ==========================================
            // 13. Allocate stock from earliest expiry
            // ==========================================

            decimal quantityNeeded = requiredQuantity;

            foreach (var batch in eligibleBatches)
            {
                if (quantityNeeded <= 0)
                {
                    break;
                }

                if (batch.AvailableQuantity <= 0)
                {
                    continue;
                }

                decimal allocateQuantity = Math.Min(
                    quantityNeeded,
                    batch.AvailableQuantity);

                batch.AllocatedQuantity =
                    allocateQuantity;

                result.Allocations.Add(batch);

                quantityNeeded -= allocateQuantity;
            }

            // ==========================================
            // 14. Final verification
            // ==========================================

            result.IsSufficient =
                quantityNeeded == 0;

            if (!result.IsSufficient)
            {
                result.Allocations.Clear();

                result.Message =
                    "Unable to allocate stock.";

                return result;
            }

            result.Message =
                "FEFO allocation calculated successfully.";

            return result;
        }
    }
}