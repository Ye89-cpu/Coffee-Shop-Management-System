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

            var dashboard = new InventoryDashboardViewModel();

            foreach (var rawItem in rawItems)
            {
                decimal physicalStock =
                    rawItem.Inventory?.QuantityOnHand ?? 0m;

                decimal expiredStock = 0m;
                decimal reservedStock = 0m;
                decimal availableStock = 0m;
                decimal batchTotal = 0m;

                bool hasMismatch = physicalStock < 0m;

                // Calculate each batch separately
                foreach (var batch in rawItem.SupplierDeliveryItems)
                {
                    decimal remaining = batch.QuantityRemaining;
                    batchTotal += remaining;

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
            dashboard.Batches = dashboard.Batches
                .OrderBy(x =>
                    x.ExpiryDate ?? DateOnly.MaxValue)
                .ThenBy(x => x.SupplierDeliveryItemId)
                .ToList();

            return dashboard;
        }

        public async Task DisposeExpiredBatchAsync(
            int batchId,
            int userId,
            string reason)
        {
            if (userId <= 0)
                throw new InvalidOperationException(
                    "Invalid user account.");

            if (string.IsNullOrWhiteSpace(reason)
                || reason.Trim().Length > 300)
            {
                throw new InvalidOperationException(
                    "Please enter a valid disposal reason.");
            }

            var now = DateTime.Now;
            var today = DateOnly.FromDateTime(now);

            // Start atomic transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Find batch
            var batch = await _context.SupplierDeliveryItems
                .FirstOrDefaultAsync(b =>
                    b.SupplierDeliveryItemId == batchId);

            if (batch == null)
                throw new InvalidOperationException(
                    "Batch not found.");

            // Only expired batches can be disposed here
            if (!batch.ExpiryDate.HasValue ||
                batch.ExpiryDate.Value >= today)
            {
                throw new InvalidOperationException(
                    "This batch has not expired.");
            }

            // Prevent duplicate disposal
            if (batch.QuantityRemaining <= 0m)
                throw new InvalidOperationException(
                    "This batch has already been depleted or disposed.");

            // Protect active order reservations
            bool hasReservation =
                await _context.OrderIngredientReservations
                    .AnyAsync(r =>
                        r.SupplierDeliveryItemId == batchId &&
                        r.Status == "Reserved" &&
                        (!r.ExpiresAt.HasValue ||
                         r.ExpiresAt.Value > now));

            if (hasReservation)
                throw new InvalidOperationException(
                    "Resolve existing stock reservations before disposal.");

            // Find inventory
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i =>
                    i.RawItemId == batch.RawItemId);

            if (inventory == null)
                throw new InvalidOperationException(
                    "Inventory record not found.");

            // Verify stock and batch balances
            decimal batchTotal =
                await _context.SupplierDeliveryItems
                    .Where(b => b.RawItemId == batch.RawItemId)
                    .SumAsync(b => (decimal?)b.QuantityRemaining) ?? 0m;

            if (inventory.QuantityOnHand < 0m ||
                inventory.QuantityOnHand != batchTotal)
                throw new InvalidOperationException(
                    "Stock mismatch detected. Check inventory first.");

            decimal expiredQuantity = batch.QuantityRemaining;
            decimal totalBefore = inventory.QuantityOnHand;

            if (totalBefore < expiredQuantity)
                throw new InvalidOperationException(
                    "Inventory balance is insufficient.");

            decimal totalAfter = totalBefore - expiredQuantity;

            // Deduct aggregate stock
            inventory.QuantityOnHand = totalAfter;
            inventory.UpdatedAt = now;

            // Clear disposed batch balance
            batch.QuantityRemaining = 0m;

            // Record inventory audit history
            var history = new InventoryTransaction
            {
                RawItemId = batch.RawItemId,
                SupplierDeliveryItemId =
                    batch.SupplierDeliveryItemId,
                UserId = userId,
                TransactionType = "Expired",
                QuantityChange = -expiredQuantity,
                TotalQuantityBefore = totalBefore,
                TotalQuantityAfter = totalAfter,
                BatchQuantityBefore = expiredQuantity,
                BatchQuantityAfter = 0m,
                UnitCost = batch.UnitCost,
                Notes = "Expired stock disposal: " + reason.Trim(),
                CreatedAt = now
            };

            _context.InventoryTransactions.Add(history);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}