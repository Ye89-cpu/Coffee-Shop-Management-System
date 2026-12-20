using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CoffeeShopTestDb.Services.Business
{
    public partial class ProductionService
    {
        // ==========================================
        // Confirm Production
        // ==========================================

        public async Task<int> ConfirmProductionAsync(
            int productionRecipeId,
            int batchCount,
            decimal actualQuantity,
            DateOnly expiryDate,
            int producedByUserId,
            Guid clientRequestId,
            string? notes = null)
        {
            // ==========================================
            // 1. Validate request
            // ==========================================

            if (clientRequestId == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Invalid production request ID.");
            }

            if (producedByUserId <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid production user.");
            }

            notes = string.IsNullOrWhiteSpace(notes)
                ? null
                : notes.Trim();

            if (notes?.Length > 500)
            {
                throw new InvalidOperationException(
                    "Notes cannot exceed 500 characters.");
            }

            // Run confirmation in a fresh request scope.
            // Do not include unrelated pending changes.

            if (_context.ChangeTracker.HasChanges())
            {
                throw new InvalidOperationException(
                    "Pending changes exist. Start a fresh request.");
            }

            _context.ChangeTracker.Clear();

            // ==========================================
            // 2. Begin database transaction
            // ==========================================

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // ==========================================
                // 3. Prevent duplicate production
                // ==========================================

                var existingBatch =
                    await _context.ProductionBatches
                        .FromSqlInterpolated(
                            $"""
                            SELECT *
                            FROM dbo.ProductionBatch
                            WITH (UPDLOCK, HOLDLOCK)
                            WHERE ClientRequestId = {clientRequestId}
                            """)
                        .AsNoTracking()
                        .Include(b => b.FinishedProductBatch)
                        .SingleOrDefaultAsync();

                if (existingBatch != null)
                {
                    if (existingBatch.ProductionRecipeId
                            != productionRecipeId ||
                        existingBatch.BatchCount != batchCount ||
                        existingBatch.ActualQuantity
                            != actualQuantity ||
                        existingBatch.ProducedByUserId
                            != producedByUserId ||
                        existingBatch.FinishedProductBatch?.ExpiryDate
                            != expiryDate ||
                        existingBatch.Notes != notes)
                    {
                        throw new InvalidOperationException(
                            "This request ID belongs to another production.");
                    }

                    if (existingBatch.Status != "Completed")
                    {
                        throw new InvalidOperationException(
                            "This production request is no longer completed.");
                    }

                    await transaction.CommitAsync();

                    return existingBatch.ProductionBatchId;
                }

                var now = DateTime.Now;

                var today = DateOnly.FromDateTime(now);

                // ==========================================
                // 4. Validate expiry date
                // ==========================================

                if (expiryDate < today)
                {
                    throw new InvalidOperationException(
                        "Expiry date cannot be in the past.");
                }

                // ==========================================
                // 5. Recalculate stock and production costs
                // ==========================================

                var preview = await PreviewAsync(
                    productionRecipeId,
                    batchCount,
                    actualQuantity);

                if (!preview.CanProduce)
                {
                    throw new InvalidOperationException(
                        preview.Errors.Count > 0
                            ? string.Join(" | ", preview.Errors)
                            : "Production cannot be completed.");
                }

                decimal actualTotalCost =
                    preview.AllocatedTotalCost
                    ?? throw new InvalidOperationException(
                        "Production cost is missing.");

                decimal finishedUnitCost =
                    preview.UnitCost
                    ?? throw new InvalidOperationException(
                        "Finished product cost is missing.");

                // InventoryTransaction.UnitCost is decimal(18,2)

                decimal transactionUnitCost =
                    decimal.Round(
                        finishedUnitCost,
                        2,
                        MidpointRounding.AwayFromZero);

                if (transactionUnitCost >
                    9999999999999999.99m)
                {
                    throw new InvalidOperationException(
                        "Unit cost exceeds transaction limits.");
                }

                // ==========================================
                // 6. Generate production batch number
                // ==========================================

                string batchNumber =
                    $"PB-{now:yyyyMMdd}-{Guid.NewGuid():N}"
                    .ToUpperInvariant();

                // ==========================================
                // 7. Create production batch
                // ==========================================

                var productionBatch = new ProductionBatch
                {
                    ClientRequestId = clientRequestId,

                    BatchNumber = batchNumber,

                    ProductionRecipeId = productionRecipeId,

                    OutputRawItemId = preview.OutputRawItemId,

                    BatchCount = batchCount,

                    YieldPerBatch = preview.YieldPerBatch,

                    ExpectedQuantity =
                        preview.ExpectedQuantity,

                    ActualQuantity =
                        preview.ActualQuantity,

                    EstimatedTotalCost =
                        preview.EstimatedTotalCost,

                    ActualTotalCost = actualTotalCost,

                    UnitCost = finishedUnitCost,

                    ProducedAt = now,

                    ProducedByUserId = producedByUserId,

                    Status = "Completed",

                    Notes = notes,

                    CreatedAt = now
                };

                _context.ProductionBatches.Add(
                    productionBatch);

                // ==========================================
                // 8. Deduct raw material stock
                // ==========================================

                foreach (var ingredient in preview.Ingredients
                    .OrderBy(i => i.RawItemId))
                {
                    var inventory =
                        await _context.Inventories
                            .SingleOrDefaultAsync(i =>
                                i.RawItemId ==
                                ingredient.RawItemId);

                    if (inventory == null)
                    {
                        throw new InvalidOperationException(
                            $"{ingredient.RawItemName}: " +
                            "Inventory record not found.");
                    }

                    if (inventory.QuantityOnHand <
                        ingredient.RequiredQuantity)
                    {
                        throw new InvalidOperationException(
                            $"{ingredient.RawItemName}: " +
                            "Insufficient inventory.");
                    }

                    foreach (var allocation in
                        ingredient.Allocations)
                    {
                        var sourceBatch =
                            await _context.SupplierDeliveryItems
                                .SingleOrDefaultAsync(b =>
                                    b.SupplierDeliveryItemId ==
                                    allocation.SupplierDeliveryItemId
                                    &&
                                    b.RawItemId ==
                                    ingredient.RawItemId);

                        if (sourceBatch == null)
                        {
                            throw new InvalidOperationException(
                                "Source stock batch not found.");
                        }

                        // ==================================
                        // 9. Validate source batch
                        // ==================================

                        if (sourceBatch.ExpiryDate.HasValue &&
                            sourceBatch.ExpiryDate.Value < today)
                        {
                            throw new InvalidOperationException(
                                $"{ingredient.RawItemName}: " +
                                "Stock batch has expired.");
                        }

                        decimal quantityUsed =
                            allocation.AllocatedQuantity;

                        decimal availableQuantity =
                            sourceBatch.QuantityRemaining -
                            allocation.ReservedQuantity;

                        if (quantityUsed <= 0 ||
                            availableQuantity < quantityUsed ||
                            sourceBatch.QuantityRemaining !=
                                allocation.QuantityBefore ||
                            sourceBatch.UnitCost !=
                                allocation.UnitCost)
                        {
                            throw new InvalidOperationException(
                                $"{ingredient.RawItemName}: " +
                                "Stock changed. Please try again.");
                        }

                        // ==================================
                        // 10. Calculate balances
                        // ==================================

                        decimal totalBefore =
                            inventory.QuantityOnHand;

                        decimal totalAfter =
                            totalBefore - quantityUsed;

                        decimal batchBefore =
                            sourceBatch.QuantityRemaining;

                        decimal batchAfter =
                            batchBefore - quantityUsed;

                        if (totalAfter < 0 ||
                            batchAfter < 0)
                        {
                            throw new InvalidOperationException(
                                "Negative stock is not allowed.");
                        }

                        // ==================================
                        // 11. Update ingredient inventory
                        // ==================================

                        inventory.QuantityOnHand =
                            totalAfter;

                        inventory.UpdatedAt = now;

                        sourceBatch.QuantityRemaining =
                            batchAfter;

                        // ==================================
                        // 12. Save consumed ingredient
                        // ==================================

                        var productionItem =
                            new ProductionBatchItem
                            {
                                ProductionBatch =
                                    productionBatch,

                                RawItemId =
                                    ingredient.RawItemId,

                                SupplierDeliveryItemId =
                                    sourceBatch.SupplierDeliveryItemId,

                                QuantityUsed = quantityUsed,

                                UnitCost = sourceBatch.UnitCost,

                                TotalCost =
                                    quantityUsed *
                                    sourceBatch.UnitCost
                            };

                        _context.ProductionBatchItems.Add(
                            productionItem);

                        // ==================================
                        // 13. Production OUT transaction
                        // ==================================

                        var stockOut =
                            new InventoryTransaction
                            {
                                RawItemId =
                                    ingredient.RawItemId,

                                SupplierDeliveryItemId =
                                    sourceBatch.SupplierDeliveryItemId,

                                ProductionBatch =
                                    productionBatch,

                                UserId = producedByUserId,

                                TransactionType =
                                    "ProductionOut",

                                QuantityChange =
                                    -quantityUsed,

                                TotalQuantityBefore =
                                    totalBefore,

                                TotalQuantityAfter =
                                    totalAfter,

                                BatchQuantityBefore =
                                    batchBefore,

                                BatchQuantityAfter =
                                    batchAfter,

                                UnitCost =
                                    sourceBatch.UnitCost,

                                Notes =
                                    $"Production OUT: {batchNumber}",

                                CreatedAt = now
                            };

                        _context.InventoryTransactions.Add(
                            stockOut);
                    }
                }

                // ==========================================
                // 14. Get finished product inventory
                // ==========================================

                var finishedInventory =
                    await _context.Inventories
                        .SingleOrDefaultAsync(i =>
                            i.RawItemId ==
                            preview.OutputRawItemId);

                decimal supplierBalance =
                    await _context.SupplierDeliveryItems
                        .Where(b =>
                            b.RawItemId ==
                            preview.OutputRawItemId)
                        .SumAsync(b =>
                            (decimal?)b.QuantityRemaining)
                    ?? 0m;

                decimal productionBalance =
                    await _context.FinishedProductBatches
                        .Where(b =>
                            b.RawItemId ==
                            preview.OutputRawItemId)
                        .SumAsync(b =>
                            (decimal?)b.QuantityRemaining)
                    ?? 0m;

                decimal recordedBalance =
                    finishedInventory?.QuantityOnHand ?? 0m;

                if (recordedBalance < 0 ||
                    recordedBalance !=
                        supplierBalance + productionBalance)
                {
                    throw new InvalidOperationException(
                        "Finished product stock mismatch.");
                }

                if (finishedInventory == null)
                {
                    finishedInventory = new Inventory
                    {
                        RawItemId =
                            preview.OutputRawItemId,

                        QuantityOnHand = 0m,

                        UpdatedAt = now
                    };

                    _context.Inventories.Add(
                        finishedInventory);
                }

                // ==========================================
                // 15. Calculate finished product stock
                // ==========================================

                decimal finishedBefore =
                    finishedInventory.QuantityOnHand;

                decimal finishedAfter =
                    finishedBefore + preview.ActualQuantity;

                if (finishedAfter > MaxQuantity)
                {
                    throw new InvalidOperationException(
                        "Finished product exceeds inventory limits.");
                }

                finishedInventory.QuantityOnHand =
                    finishedAfter;

                finishedInventory.UpdatedAt = now;

                // ==========================================
                // 16. Create finished product batch
                // ==========================================

                var finishedBatch =
                    new FinishedProductBatch
                    {
                        ProductionBatch =
                            productionBatch,

                        RawItemId =
                            preview.OutputRawItemId,

                        QuantityProduced =
                            preview.ActualQuantity,

                        QuantityRemaining =
                            preview.ActualQuantity,

                        UnitCost =
                            finishedUnitCost,

                        ExpiryDate = expiryDate,

                        CreatedAt = now
                    };

                _context.FinishedProductBatches.Add(
                    finishedBatch);

                // ==========================================
                // 17. Production IN transaction
                // ==========================================

                var stockIn =
                    new InventoryTransaction
                    {
                        RawItemId =
                            preview.OutputRawItemId,

                        ProductionBatch =
                            productionBatch,

                        FinishedProductBatch =
                            finishedBatch,

                        UserId = producedByUserId,

                        TransactionType =
                            "ProductionIn",

                        QuantityChange =
                            preview.ActualQuantity,

                        TotalQuantityBefore =
                            finishedBefore,

                        TotalQuantityAfter =
                            finishedAfter,

                        BatchQuantityBefore = 0m,

                        BatchQuantityAfter =
                            preview.ActualQuantity,

                        UnitCost =
                            transactionUnitCost,

                        Notes =
                            $"Production IN: {batchNumber}",

                        CreatedAt = now
                    };

                _context.InventoryTransactions.Add(
                    stockIn);

                // ==========================================
                // 18. Final validation
                // ==========================================

                if (DateOnly.FromDateTime(DateTime.Now)
                    != today)
                {
                    throw new InvalidOperationException(
                        "Production date changed. Please retry.");
                }

                // ==========================================
                // 19. Save all changes
                // ==========================================

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return productionBatch.ProductionBatchId;
            }
            catch
            {
                // Roll back all stock and production changes

                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                throw;
            }
        }
    }
}