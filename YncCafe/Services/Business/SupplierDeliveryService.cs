
using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels;

using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class SupplierDeliveryService
    {

        private readonly CoffeeShopBusinessDbContext _context;

        private readonly PriceChangeService _priceChangeService;

        public SupplierDeliveryService(
            CoffeeShopBusinessDbContext context,
            PriceChangeService priceChangeService)
        {
            _context = context;
            _priceChangeService = priceChangeService;
        }


        public async Task<int> CreateAsync(
            SupplierDeliveryCreateViewModel model,
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (userId <= 0)
                throw new InvalidOperationException(
                    "Invalid user account.");

            if (model.Items == null || model.Items.Count == 0)
                throw new InvalidOperationException(
                    "Please add at least one raw item.");

            if (model.Items.Any(x =>
                x.RawItemId <= 0 ||
                x.QuantityReceived <= 0 ||
                x.UnitCost < 0))
            {
                throw new InvalidOperationException(
                    "Invalid raw item information.");
            }

            if (model.Items.Any(x =>
                x.ExpiryDate.HasValue &&
                x.ExpiryDate.Value.Date < model.DeliveredAt.Date))
            {
                throw new InvalidOperationException(
                    "Expiry date cannot be earlier than delivery date.");
            }

            // Start SQL transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken
                );

            // Check supplier
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(
                    x => x.SupplierId == model.SupplierId
                         && x.IsActive,
                    cancellationToken
                );

            if (supplier == null)
                throw new InvalidOperationException(
                    "Supplier not found or inactive.");

            // Load all active raw items
            var rawItemIds = model.Items
                .Select(x => x.RawItemId)
                .Distinct()
                .ToList();

            var rawItems = await _context.RawItems
                .Where(x =>
                    rawItemIds.Contains(x.RawItemId)
                    && x.IsActive)
                .ToDictionaryAsync(
                    x => x.RawItemId,
                    cancellationToken
                );

            if (rawItems.Count != rawItemIds.Count)
                throw new InvalidOperationException(
                    "One or more raw items are unavailable.");

            // Create delivery header
            var delivery = new SupplierDelivery
            {
                SupplierId = model.SupplierId,

                RecordedByUserId = userId,

                DeliveredByName =
                    model.DeliveredByName.Trim(),

                DeliveredAt = model.DeliveredAt,

                Notes = string.IsNullOrWhiteSpace(model.Notes)
                    ? null
                    : model.Notes.Trim()
            };

            _context.SupplierDeliveries.Add(delivery);

            // Keep one Inventory object per RawItem
            var inventoryMap = new Dictionary<int, Inventory>();

            var pendingTransactions =
                new List<PendingInventoryRecord>();

            // Process each delivered batch
            foreach (var input in model.Items)
            {
                var rawItem = rawItems[input.RawItemId];

                // Validate SQL decimal precision
                if (decimal.Round(input.QuantityReceived, 3)
                    != input.QuantityReceived)
                {
                    throw new InvalidOperationException(
                        "Quantity allows only 3 decimal places.");
                }

                if (decimal.Round(input.UnitCost, 2)
                    != input.UnitCost)
                {
                    throw new InvalidOperationException(
                        "Unit cost allows only 2 decimal places.");
                }

                // Detect purchase price changes
                await _priceChangeService.DetectPriceChangeAsync(
                    rawItem,
                    model.SupplierId,
                    input.UnitCost,
                    cancellationToken
                );


                if (!inventoryMap.TryGetValue(
                    input.RawItemId,
                    out var inventory))
                {
                    inventory = await _context.Inventories
                        .FirstOrDefaultAsync(
                            x => x.RawItemId == input.RawItemId,
                            cancellationToken
                        );

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            RawItemId = input.RawItemId,
                            QuantityOnHand = 0m,
                            UpdatedAt = DateTime.Now
                        };

                        _context.Inventories.Add(inventory);
                    }

                    inventoryMap.Add(
                        input.RawItemId,
                        inventory
                    );
                }

                // Calculate total stock
                decimal totalBefore =
                    inventory.QuantityOnHand;

                decimal totalAfter =
                    totalBefore + input.QuantityReceived;

                inventory.QuantityOnHand = totalAfter;
                inventory.UpdatedAt = DateTime.Now;

                // Create batch
                var batch = new SupplierDeliveryItem
                {
                    RawItemId = input.RawItemId,

                    BatchNumber =
                        string.IsNullOrWhiteSpace(input.BatchNumber)
                        ? null
                        : input.BatchNumber.Trim(),

                    QuantityReceived = input.QuantityReceived,

                    QuantityRemaining = input.QuantityReceived,

                    UnitCost = input.UnitCost,

                    ExpiryDate = input.ExpiryDate.HasValue
                        ? DateOnly.FromDateTime(
                            input.ExpiryDate.Value.Date)
                        : null
                };

                delivery.SupplierDeliveryItems.Add(batch);

                pendingTransactions.Add(
                    new PendingInventoryRecord
                    {
                        Batch = batch,
                        RawItemId = input.RawItemId,
                        Quantity = input.QuantityReceived,
                        TotalBefore = totalBefore,
                        TotalAfter = totalAfter,
                        UnitCost = input.UnitCost,
                        BatchNumber = batch.BatchNumber
                    }
                );
            }

            // Save delivery, batches and inventory
            await _context.SaveChangesAsync(cancellationToken);

            // Create stock transaction records
            foreach (var record in pendingTransactions)
            {
                var stockTransaction = new InventoryTransaction
                {
                    RawItemId = record.RawItemId,

                    SupplierDeliveryItemId =
                        record.Batch.SupplierDeliveryItemId,

                    UserId = userId,

                    TransactionType = "StockReceived",

                    QuantityChange = record.Quantity,

                    TotalQuantityBefore = record.TotalBefore,

                    TotalQuantityAfter = record.TotalAfter,

                    BatchQuantityBefore = 0m,

                    BatchQuantityAfter = record.Quantity,

                    UnitCost = record.UnitCost,

                    Notes = $"Supplier Delivery #{delivery.SupplierDeliveryId}"
                        + (string.IsNullOrWhiteSpace(record.BatchNumber)
                            ? ""
                            : $" | Batch: {record.BatchNumber}"),

                    CreatedAt = DateTime.Now
                };

                _context.InventoryTransactions.Add(
                    stockTransaction
                );
            }

            await _context.SaveChangesAsync(cancellationToken);

            // Commit everything together
            await transaction.CommitAsync(cancellationToken);

            return delivery.SupplierDeliveryId;
        }

        private class PendingInventoryRecord
        {
            public SupplierDeliveryItem Batch { get; set; } = null!;

            public int RawItemId { get; set; }

            public decimal Quantity { get; set; }

            public decimal TotalBefore { get; set; }

            public decimal TotalAfter { get; set; }

            public decimal UnitCost { get; set; }

            public string? BatchNumber { get; set; }
        }
    }
}
