using System.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class CashierOrderService
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private const string Pending = "Pending";
        private const string Confirmed = "Confirmed";
        private const string Cancelled = "Cancelled";

        public CashierOrderService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. CONFIRM CUSTOMER ORDER
        // =====================================

        public async Task ConfirmAsync(
            int orderId,
            int cashierUserId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(i =>
                    i.OrderIngredientReservations)
                .FirstOrDefaultAsync(o =>
                    o.OrderId == orderId);

            if (order == null)
                throw new InvalidOperationException(
                    "Order not found.");

            // Prevent duplicate confirmation

            if (order.Status != Pending)
                throw new InvalidOperationException(
                    "Only pending orders can be confirmed.");

            var reservations = order.OrderItems
                .SelectMany(i =>
                    i.OrderIngredientReservations)
                .ToList();

            if (order.OrderItems.Count == 0 ||
                order.OrderItems.Any(i =>
                    i.OrderIngredientReservations.Count == 0) ||
                reservations.Any(r =>
                    r.Status != "Reserved" ||
                    r.QuantityReserved <= 0))
            {
                throw new InvalidOperationException(
                    "Invalid order reservations.");
            }

            // =====================================
            // 2. LOAD INVENTORY AND BATCHES
            // =====================================

            var rawItemIds = reservations
                .Select(r => r.RawItemId)
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            var inventories = await _context.Inventories
                .Where(i =>
                    rawItemIds.Contains(i.RawItemId))
                .ToDictionaryAsync(i => i.RawItemId);

            var now = DateTime.Now;
            var batches = await OrderStockBatch.LoadAsync(_context, rawItemIds, now);
            var lookup = batches.ToDictionary(b => b.Key);
            var today = DateOnly.FromDateTime(now);
            foreach (var id in rawItemIds)
            {
                if (!inventories.TryGetValue(id, out var inv) ||
                    inv.QuantityOnHand != batches.Where(b => b.RawItemId == id).Sum(b => b.Remaining))
                    throw new InvalidOperationException("Inventory and batch stock mismatch.");
            }
            foreach (var r in reservations)
            {
                if (r.ExpiresAt <= now)
                    throw new InvalidOperationException("Order reservation has expired.");
                if (!lookup.TryGetValue(new(r.SupplierDeliveryItemId, r.FinishedProductBatchId), out var b) ||
                    b.RawItemId != r.RawItemId || b.ExpiryDate < today)
                    throw new InvalidOperationException("Reserved batch is invalid or expired. Reject and reorder.");
            }
            // Consume the exact batches held by this order, even if newer stock has arrived.
            foreach (var reservation in reservations.OrderBy(r => r.RawItemId).ThenBy(r => r.ReservationId))
            {
                var batch = lookup[new(reservation.SupplierDeliveryItemId, reservation.FinishedProductBatchId)];

                var inventory = inventories[
                    reservation.RawItemId];

                decimal quantity =
                    reservation.QuantityReserved;

                if (batch.Remaining < quantity ||
                    inventory.QuantityOnHand < quantity)
                {
                    throw new InvalidOperationException(
                        "Insufficient physical stock.");
                }

                decimal batchBefore =
                    batch.Remaining;

                decimal totalBefore =
                    inventory.QuantityOnHand;

                // Deduct actual batch stock

                batch.Deduct(quantity);

                // Deduct actual inventory stock

                inventory.QuantityOnHand -= quantity;

                inventory.UpdatedAt = now;

                // Consume reservation

                reservation.Status = "Consumed";

                reservation.ConsumedAt = now;

                // =================================
                // 7. RECORD INVENTORY TRANSACTION
                // =================================

                var stockTransaction =
                    new InventoryTransaction
                    {
                        RawItemId =
                            reservation.RawItemId,

                        SupplierDeliveryItemId =
                            batch.Key.SupplierId,
                        FinishedProductBatchId = batch.Key.FinishedId,

                        OrderId = order.OrderId,

                        OrderItemId =
                            reservation.OrderItemId,

                        UserId = cashierUserId,

                        TransactionType =
                            "OrderConsumption",

                        QuantityChange = -quantity,

                        TotalQuantityBefore =
                            totalBefore,

                        TotalQuantityAfter =
                            inventory.QuantityOnHand,

                        BatchQuantityBefore =
                            batchBefore,

                        BatchQuantityAfter =
                            batch.Remaining,

                        UnitCost = batch.UnitCost,

                        Notes =
                            $"Order #{order.OrderId} confirmed.",

                        CreatedAt = now
                    };

                _context.InventoryTransactions.Add(
                    stockTransaction);
            }

            // =====================================
            // 8. UPDATE ORDER STATUS
            // =====================================

            // Recheck timeout before saving

            if (reservations.Any(r =>
                r.ExpiresAt.HasValue &&
                r.ExpiresAt.Value <= DateTime.Now))
            {
                throw new InvalidOperationException(
                    "Order reservation has expired.");
            }

            if (DateTime.Now.Date != now.Date)
                throw new InvalidOperationException("Business date changed. Refresh and check again.");

            if (order.TotalAmount == 0m)
            {
                var isReward = await _context
                    .CustomerLoyaltyTransactions
                    .AnyAsync(x =>
                        x.OrderId == order.OrderId &&
                        x.UserId == order.CustomerUserId &&
                        x.TransactionType == "Redeem" &&
                        x.CupChange == -20);

                var wasRestored = await _context
                    .CustomerLoyaltyTransactions
                    .AnyAsync(x =>
                        x.OrderId == order.OrderId &&
                        x.TransactionType == "Restore");

                if (!isReward ||
                    wasRestored ||
                    order.CustomerUserId == null ||
                    order.OrderItems.Count != 1 ||
                    order.OrderItems.Single().Quantity != 1)
                {
                    throw new InvalidOperationException(
                        "Invalid free reward order.");
                }

                order.Status = "Completed";
            }
            else
            {
                order.Status = Confirmed;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // =====================================
        // 9. REJECT CUSTOMER ORDER
        // =====================================

        public async Task RejectAsync(int orderId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(i =>
                    i.OrderIngredientReservations)
                .FirstOrDefaultAsync(o =>
                    o.OrderId == orderId);

            if (order == null)
                throw new InvalidOperationException(
                    "Order not found.");

            if (order.Status != Pending)
                throw new InvalidOperationException(
                    "Only pending orders can be rejected.");

            DateTime now = DateTime.Now;

            var reservations = order.OrderItems
                .SelectMany(i =>
                    i.OrderIngredientReservations)
                .ToList();

            if (reservations.Any(r =>
                r.Status == "Consumed"))
            {
                throw new InvalidOperationException(
                    "Consumed reservations cannot be released.");
            }

            foreach (var reservation in reservations)
            {
                if (reservation.Status != "Reserved")
                    continue;

                reservation.Status =
                    reservation.ExpiresAt.HasValue &&
                    reservation.ExpiresAt.Value <= now
                    ? "Expired"
                    : "Released";

                reservation.ReleasedAt = now;
            }

            order.Status = Cancelled;

            await LoyaltyService.RestoreRewardAsync(
                _context,
                order.OrderId);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // =====================================
        // 10. EXPIRE PENDING ORDERS
        // =====================================

        public async Task<int> ExpirePendingOrdersAsync()
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            DateTime now = DateTime.Now;

            var orders = await _context.Orders
                .Where(o =>
                    o.Status == Pending &&
                    o.OrderItems.Any(i =>
                        i.OrderIngredientReservations.Any(r =>
                            r.Status == "Reserved" &&
                            r.ExpiresAt.HasValue &&
                            r.ExpiresAt.Value <= now)))
                .OrderBy(o => o.OrderId)
                .Take(50)
                .Include(o => o.OrderItems)
                .ThenInclude(i =>
                    i.OrderIngredientReservations)
                .ToListAsync();

            int expiredCount = 0;

            foreach (var order in orders)
            {
                var reservations = order.OrderItems
                    .SelectMany(i =>
                        i.OrderIngredientReservations)
                    .ToList();

                if (reservations.Any(r =>
                    r.Status == "Consumed"))
                {
                    continue;
                }

                foreach (var reservation in reservations)
                {
                    if (reservation.Status != "Reserved")
                        continue;

                    reservation.Status = "Expired";

                    reservation.ReleasedAt = now;
                }

                order.Status = Cancelled;

                await LoyaltyService.RestoreRewardAsync(
                    _context,
                    order.OrderId);

                expiredCount++;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return expiredCount;
        }
    }
}