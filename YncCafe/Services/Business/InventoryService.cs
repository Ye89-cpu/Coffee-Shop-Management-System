using System.Data;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class InventoryService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public InventoryService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        public async Task<InventoryDashboardViewModel>
            GetDashboardAsync()

        {
            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);

            // Load raw items, stock, batches and active reservations
            var rawItems = await _context.RawItems
                .AsNoTracking()
                .Include(r => r.RawItemType)
                .Include(r => r.Inventory)
                .Include(r => r.SupplierDeliveryItems)
                .ThenInclude(b => b.OrderIngredientReservations
                    .Where(x =>
                        x.Status == "Reserved" &&
                        (!x.ExpiresAt.HasValue ||
                         x.ExpiresAt.Value > now)))
                .AsSingleQuery()
                .OrderBy(r => r.Name)
                .ToListAsync();
            // ==========================================
            // Load finished product stock batches
            // ==========================================

            var finishedBatches =
                await _context.FinishedProductBatches
                    .AsNoTracking()

                    .Include(b => b.ProductionBatch)

                    .Include(b => b.OrderIngredientReservations
                        .Where(r =>
                            r.Status == "Reserved" &&
                            (
                                r.ExpiresAt == null ||
                                r.ExpiresAt > now
                            )))

                    .AsSingleQuery()
                    .ToListAsync();

            var finishedBatchLookup =
                finishedBatches.ToLookup(b => b.RawItemId);
            var dashboard = new InventoryDashboardViewModel();

            foreach (var rawItem in rawItems)
            {
                decimal physicalStock =
                    rawItem.Inventory?.QuantityOnHand ?? 0m;

                decimal expiredStock = 0m;
                decimal reservedStock = 0m;
                decimal availableStock = 0m;
                decimal batchTotal = 0m;
                decimal supplierStock = 0m;

                decimal productionStock = 0m;

                bool hasMismatch = physicalStock < 0m;

                // Calculate each batch separately
                foreach (var batch in rawItem.SupplierDeliveryItems)
                {
                    decimal remaining = batch.QuantityRemaining;

                    batchTotal += remaining;

                    supplierStock += remaining;

                    bool isExpired =
                        batch.ExpiryDate.HasValue &&
                        batch.ExpiryDate.Value < today;

                    decimal batchReserved =
                        batch.OrderIngredientReservations
                            .Sum(x => x.QuantityReserved);

                    if (remaining < 0m ||
                        batchReserved > remaining ||
                        batch.OrderIngredientReservations.Any(r =>
                            r.QuantityReserved <= 0m ||
                            r.RawItemId != rawItem.RawItemId))
                    {
                        hasMismatch = true;
                    }

                    if (isExpired)
                    {
                        expiredStock += remaining;
                    }
                    else
                    {
                        reservedStock += batchReserved;
                        availableStock += Math.Max(
                            0m,
                            remaining - batchReserved
                        );
                    }

                    // Calculate expiry days
                    int? daysRemaining = null;
                    string expiryStatus = "No Expiry Recorded";

                    if (batch.ExpiryDate.HasValue)
                    {
                        daysRemaining =
                            batch.ExpiryDate.Value.DayNumber
                            - today.DayNumber;

                        if (daysRemaining.Value < 0)
                        {
                            expiryStatus = "Expired";
                        }
                        else if (daysRemaining.Value == 0)
                        {
                            expiryStatus = "Expires Today";
                        }
                        else if (daysRemaining.Value <= 7)
                        {
                            expiryStatus = "Expiring Soon";
                        }
                        else
                        {
                            expiryStatus = "Valid";
                        }
                    }

                    if (remaining > 0m)
                    {
                        dashboard.Batches.Add(
                            new InventoryBatchViewModel
                            {
                                SupplierDeliveryItemId =
                                    batch.SupplierDeliveryItemId,
                                RawItemName = rawItem.Name,
                                BatchNumber =
                                    batch.BatchNumber ?? "-",
                                BaseUnit = rawItem.BaseUnit,
                                QuantityReceived =
                                    batch.QuantityReceived,
                                QuantityRemaining =
                                    batch.QuantityRemaining,
                                ExpiryDate = batch.ExpiryDate,
                                DaysRemaining = daysRemaining,
                                ExpiryStatus = expiryStatus
                            }
                        );
                    }
                }
                // ==========================================
                // Calculate finished product batch balances
                // ==========================================

                foreach (var batch in
                    finishedBatchLookup[rawItem.RawItemId])
                {
                    decimal remaining = batch.QuantityRemaining;

                    decimal batchReserved =
                        batch.OrderIngredientReservations
                            .Sum(r => r.QuantityReserved);

                    // Validate production status

                    if (batch.ProductionBatch.Status != "Completed")
                    {
                        if (remaining != 0m || batchReserved != 0m)
                        {
                            hasMismatch = true;
                        }

                        continue;
                    }

                    // Validate finished product mapping

                    if ((!rawItem.IsFinishedProduct && remaining > 0m) ||
                        batch.ProductionBatch.OutputRawItemId !=
                            rawItem.RawItemId)
                    {
                        hasMismatch = true;
                    }

                    // Validate production balances

                    if (remaining < 0m ||
                        remaining > batch.QuantityProduced ||
                        batchReserved < 0m ||
                        batchReserved > remaining ||
                        batch.UnitCost < 0m ||
                        batch.OrderIngredientReservations.Any(r =>
                            r.QuantityReserved <= 0m ||
                            r.RawItemId != rawItem.RawItemId))
                    {
                        hasMismatch = true;
                    }

                    if (string.Equals(
                            rawItem.BaseUnit,
                            "pcs",
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        (
                            remaining % 1m != 0 ||
                            batchReserved % 1m != 0
                        ))
                    {
                        hasMismatch = true;
                    }

                    // Add finished product stock

                    batchTotal += remaining;

                    productionStock += remaining;

                    // Expiry validation

                    bool isExpired = batch.ExpiryDate < today;

                    if (isExpired)
                    {
                        expiredStock += remaining;
                    }
                    else
                    {
                        reservedStock += batchReserved;

                        availableStock += Math.Max(
                            0m,
                            remaining - batchReserved);
                    }

                    // Calculate expiry status

                    int daysRemaining =
                        batch.ExpiryDate.DayNumber -
                        today.DayNumber;

                    string expiryStatus;

                    if (daysRemaining < 0)
                    {
                        expiryStatus = "Expired";
                    }
                    else if (daysRemaining == 0)
                    {
                        expiryStatus = "Expires Today";
                    }
                    else if (daysRemaining <= 7)
                    {
                        expiryStatus = "Expiring Soon";
                    }
                    else
                    {
                        expiryStatus = "Valid";
                    }

                    // Add production batch to inventory dashboard

                    if (remaining > 0m)
                    {
                        dashboard.Batches.Add(
                            new InventoryBatchViewModel
                            {
                                SupplierDeliveryItemId = null,

                                FinishedProductBatchId =
                                    batch.FinishedProductBatchId,

                                RawItemName = rawItem.Name,

                                BatchNumber =
                                    batch.ProductionBatch.BatchNumber,

                                BaseUnit = rawItem.BaseUnit,

                                QuantityReceived =
                                    batch.QuantityProduced,

                                QuantityRemaining = remaining,

                                ExpiryDate = batch.ExpiryDate,

                                DaysRemaining = daysRemaining,

                                ExpiryStatus = expiryStatus
                            });
                    }
                }
                // Compare aggregate stock with batch balances
                if (physicalStock != batchTotal)
                {
                    hasMismatch = true;
                }

                // Inactive or inconsistent stock is unavailable
                if (!rawItem.IsActive || hasMismatch)
                {
                    availableStock = 0m;
                }

                dashboard.Items.Add(
                    new InventoryRowViewModel
                    {
                        RawItemId = rawItem.RawItemId,
                        IsFinishedProduct = rawItem.IsFinishedProduct,

                        SupplierStock = supplierStock,

                        ProductionStock = productionStock,
                        Name = rawItem.Name,
                        Category =
                            rawItem.RawItemType?.Name ?? "Uncategorized",
                        BaseUnit = rawItem.BaseUnit,
                        PhysicalStock = physicalStock,
                        ExpiredStock = expiredStock,
                        ReservedStock = reservedStock,
                        AvailableStock = availableStock,
                        ReorderLevel = rawItem.ReorderLevel,
                        IsActive = rawItem.IsActive,
                        HasStockMismatch = hasMismatch
                    }
                );
            }

            // Dashboard summary
            dashboard.TotalRawItems =
                dashboard.Items.Count(x => x.IsActive);

            dashboard.InStockCount =
                dashboard.Items.Count(x =>
                    x.StockStatus == "In Stock");

            dashboard.LowStockCount =
                dashboard.Items.Count(x =>
                    x.StockStatus == "Low Stock");

            dashboard.OutOfStockCount =
                dashboard.Items.Count(x =>
                    x.StockStatus == "Out of Stock");

            dashboard.StockMismatchCount =
                dashboard.Items.Count(x =>
                    x.HasStockMismatch);

            dashboard.ExpiredBatchCount =
                dashboard.Batches.Count(x =>
                    x.ExpiryStatus == "Expired");

            dashboard.ExpiringSoonCount =
                dashboard.Batches.Count(x =>
                    x.DaysRemaining.HasValue &&
                    x.DaysRemaining.Value >= 0 &&
                    x.DaysRemaining.Value <= 7);

            // Earliest expiry first; undated batches last
            // Unified FEFO sorting

            dashboard.Batches = dashboard.Batches

                .OrderBy(x => !x.ExpiryDate.HasValue)

                .ThenBy(x => x.ExpiryDate)

                .ThenBy(x => x.FinishedProductBatchId.HasValue)

                .ThenBy(x =>
                    x.SupplierDeliveryItemId ??
                    x.FinishedProductBatchId)

                .ToList();

            return dashboard;
        }

        public async Task DisposeExpiredBatchAsync(int? batchId, int? finishedBatchId,
            decimal expectedRemaining, int userId, string reason)
        {
            if (batchId.HasValue == finishedBatchId.HasValue || (batchId ?? finishedBatchId) <= 0 ||
                userId <= 0 || expectedRemaining <= 0 || string.IsNullOrWhiteSpace(reason) ||
                reason.Trim().Length > 300)
                throw new InvalidOperationException("Select one batch and provide a disposal reason.");

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var supplier = batchId.HasValue ? await _context.SupplierDeliveryItems.AsTracking()
                .SingleOrDefaultAsync(b => b.SupplierDeliveryItemId == batchId.Value) : null;
            var product = finishedBatchId.HasValue ? await _context.FinishedProductBatches.AsTracking()
                .Include(b => b.ProductionBatch)
                .SingleOrDefaultAsync(b => b.FinishedProductBatchId == finishedBatchId.Value) : null;
            if (supplier == null && product == null)
                throw new InvalidOperationException("Batch not found.");

            int rawId = supplier?.RawItemId ?? product!.RawItemId;
            var now = DateTime.Now;
            var expiry = supplier?.ExpiryDate ?? product?.ExpiryDate;
            if (!expiry.HasValue || expiry.Value >= DateOnly.FromDateTime(now))
                throw new InvalidOperationException("Only expired stock can be recorded here.");
            decimal amount = supplier?.QuantityRemaining ?? product!.QuantityRemaining;
            if (amount <= 0m || amount != expectedRemaining)
                throw new InvalidOperationException("The batch balance changed. Reload and verify the physical quantity.");

            // Reuse dashboard checks for production status, mapping, active reservations and stock consistency.
            var snapshot = await GetDashboardAsync();
            var row = snapshot.Items.SingleOrDefault(i => i.RawItemId == rawId);
            if (row == null || row.HasStockMismatch || row.ExpiredStock < amount)
                throw new InvalidOperationException("Check inventory and expiry balances first.");
            var held = await _context.OrderIngredientReservations.AnyAsync(r =>
                r.SupplierDeliveryItemId == batchId && r.FinishedProductBatchId == finishedBatchId &&
                r.Status == "Reserved" && (r.ExpiresAt == null || r.ExpiresAt > now));
            if (held) throw new InvalidOperationException("Resolve active reservations first.");

            var inventory = await _context.Inventories.AsTracking().SingleOrDefaultAsync(i => i.RawItemId == rawId);
            if (inventory == null || inventory.QuantityOnHand != row.SupplierStock + row.ProductionStock ||
                inventory.QuantityOnHand < amount)
                throw new InvalidOperationException("Combined inventory does not match the batch balances.");

            var before = inventory.QuantityOnHand;
            inventory.QuantityOnHand -= amount;
            inventory.UpdatedAt = now;
            if (supplier != null) supplier.QuantityRemaining = 0;
            else product!.QuantityRemaining = 0;
            _context.InventoryTransactions.Add(new InventoryTransaction
            {
                RawItemId = rawId, SupplierDeliveryItemId = batchId,
                FinishedProductBatchId = finishedBatchId, ProductionBatchId = product?.ProductionBatchId,
                UserId = userId, TransactionType = "Expired", QuantityChange = -amount,
                TotalQuantityBefore = before, TotalQuantityAfter = inventory.QuantityOnHand,
                BatchQuantityBefore = amount, BatchQuantityAfter = 0,
                UnitCost = supplier?.UnitCost ?? product!.UnitCost,
                Notes = "Expired stock disposal: " + reason.Trim(), CreatedAt = now
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
