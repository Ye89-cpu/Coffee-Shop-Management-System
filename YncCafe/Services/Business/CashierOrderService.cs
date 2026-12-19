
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

            var batches = await _context
                .SupplierDeliveryItems
                .Where(b =>
                    rawItemIds.Contains(b.RawItemId))
                .Include(b =>
                    b.OrderIngredientReservations)
                .Include(b => b.SupplierDelivery)
                .ToListAsync();

            var batchLookup = batches.ToDictionary(
                b => b.SupplierDeliveryItemId);

            DateTime now = DateTime.Now;

            DateOnly today =
                DateOnly.FromDateTime(now);

            // =====================================
            // 3. CHECK RESERVATION EXPIRATION
            // =====================================

            if (reservations.Any(r =>
                r.ExpiresAt.HasValue &&
                r.ExpiresAt.Value <= now))
            {
                throw new InvalidOperationException(
                    "Order reservation has expired.");
            }

            // =====================================
            // 4. VERIFY INVENTORY CONSISTENCY
            // =====================================

            foreach (int rawItemId in rawItemIds)
            {
                if (!inventories.TryGetValue(
                    rawItemId, out var inventory))
                {
                    throw new InvalidOperationException(
                        "Inventory record not found.");
                }

                var rawBatches = batches
                    .Where(b =>
                        b.RawItemId == rawItemId)
                    .ToList();

                decimal batchTotal = rawBatches
                    .Sum(b => b.QuantityRemaining);

                if (inventory.QuantityOnHand < 0 ||
                    inventory.QuantityOnHand != batchTotal)
                {
                    throw new InvalidOperationException(
                        "Inventory and batch stock mismatch.");
                }

                foreach (var batch in rawBatches)
                {
                    var activeReservations =
                        batch.OrderIngredientReservations
                        .Where(r =>
                            r.Status == "Reserved" &&
                            (r.ExpiresAt == null ||
                             r.ExpiresAt > now))
                        .ToList();

                    if (activeReservations.Any(r =>
                        r.QuantityReserved <= 0 ||
                        r.RawItemId != batch.RawItemId))
                    {
                        throw new InvalidOperationException(
                            "Invalid batch reservation.");
                    }

                    decimal totalReserved =
                        activeReservations.Sum(
                            r => r.QuantityReserved);

                    if (batch.QuantityRemaining < 0 ||
                        totalReserved >
                            batch.QuantityRemaining)
                    {
                        throw new InvalidOperationException(
                            "Batch stock verification failed.");
                    }
                }
            }

            // =====================================
            // 5. VALIDATE RESERVED BATCHES
            // =====================================

            foreach (var reservation in reservations)
            {
                if (!batchLookup.TryGetValue(
                    reservation.SupplierDeliveryItemId,
                    out var batch))
                {
                    throw new InvalidOperationException(
                        "Reserved batch not found.");
                }

                if (batch.RawItemId !=
                    reservation.RawItemId)
                {
                    throw new InvalidOperationException(
                        "Reserved ingredient mismatch.");
                }

                if (batch.ExpiryDate.HasValue &&
                    batch.ExpiryDate.Value < today)
                {
                    throw new InvalidOperationException(
                        "A reserved ingredient batch has expired. " +
                        "Reject the order and request a new order.");
                }
            }

            // =====================================
            // 6. DEDUCT RESERVED INGREDIENTS
            // =====================================

            var orderedReservations = reservations

                .OrderBy(r => r.RawItemId)

                .ThenBy(r =>
                    batchLookup[r.SupplierDeliveryItemId]
                        .ExpiryDate == null)

                .ThenBy(r =>
                    batchLookup[r.SupplierDeliveryItemId]
                        .ExpiryDate)

                .ThenBy(r =>
                    batchLookup[r.SupplierDeliveryItemId]
                        .SupplierDelivery.DeliveredAt)

                .ThenBy(r => r.SupplierDeliveryItemId)

                .ThenBy(r => r.ReservationId)

                .ToList();

            foreach (var reservation in orderedReservations)
            {
                var batch = batchLookup[
                    reservation.SupplierDeliveryItemId];

                var inventory = inventories[
                    reservation.RawItemId];

                decimal quantity =
                    reservation.QuantityReserved;

                if (batch.QuantityRemaining < quantity ||
                    inventory.QuantityOnHand < quantity)
                {
                    throw new InvalidOperationException(
                        "Insufficient physical stock.");
                }

                decimal batchBefore =
                    batch.QuantityRemaining;

                decimal totalBefore =
                    inventory.QuantityOnHand;

                // Deduct actual batch stock

                batch.QuantityRemaining -= quantity;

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
                            batch.SupplierDeliveryItemId,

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
                            batch.QuantityRemaining,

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

            order.Status = Confirmed;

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

                expiredCount++;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return expiredCount;
        }
    }
}
