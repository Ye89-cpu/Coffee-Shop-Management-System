
using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class OrderReservationException : Exception
    {
        public OrderReservationException(string message)
            : base(message)
        {
        }
    }

    public class OrderReservationService
    {
        private readonly CoffeeShopBusinessDbContext _context;
        private readonly UnitConversionService _unitService;
        private readonly IConfiguration _configuration;

        public OrderReservationService(
            CoffeeShopBusinessDbContext context,
            UnitConversionService unitService,
            IConfiguration configuration)
        {
            _context = context;
            _unitService = unitService;
            _configuration = configuration;
        }

        public async Task<CustomerOrderReceipt> PlaceOrderAsync(
            CustomerCartRequest request)
        {
            // =====================================
            // 1. VALIDATE CUSTOMER REQUEST
            // =====================================

            if (string.IsNullOrWhiteSpace(request.Token) ||
                request.Token.Length > 100 ||
                request.RequestId == Guid.Empty)
            {
                throw new OrderReservationException(
                    "Invalid ordering request.");
            }

            if (request.Lines.Any(l =>
                    l.MenuId <= 0 ||
                    l.Quantity < 0 ||
                    l.Quantity > 1000))
            {
                throw new OrderReservationException(
                    "Invalid order quantity.");
            }

            var lines = request.Lines
                .Where(l => l.Quantity > 0)
                .OrderBy(l => l.MenuId)
                .ToList();

            if (lines.Count == 0 || lines.Count > 50)
            {
                throw new OrderReservationException(
                    "Select a valid number of menu items.");
            }

            if (lines.GroupBy(l => l.MenuId)
                .Any(g => g.Count() > 1))
            {
                throw new OrderReservationException(
                    "Duplicate menu items.");
            }

            // =====================================
            // 2. BEGIN ATOMIC TRANSACTION
            // =====================================

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // =====================================
            // 3. VALIDATE CAFE TABLE
            // =====================================

            var table = await _context.CafeTables
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.Qrtoken == request.Token &&
                    t.IsActive);

            if (table == null)
            {
                throw new OrderReservationException(
                    "Invalid or inactive cafe table.");
            }

            // =====================================
            // 4. PREVENT DUPLICATE ORDERS
            // =====================================

            int reservationMinutes =
                _configuration.GetValue<int>(
                    "QrOrdering:ReservationMinutes", 15);

            if (reservationMinutes < 1 ||
                reservationMinutes > 60)
            {
                throw new InvalidOperationException(
                    "Invalid reservation timeout configuration.");
            }

            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.ClientRequestId == request.RequestId);

            if (existingOrder != null)
            {
                if (existingOrder.CafeTableId !=
                    table.CafeTableId)
                {
                    throw new OrderReservationException(
                        "Invalid order request.");
                }

                var expiry = await _context
                    .OrderIngredientReservations
                    .Where(r =>
                        r.OrderItem.OrderId ==
                        existingOrder.OrderId)
                    .MinAsync(r => r.ExpiresAt);

                await transaction.CommitAsync();

                return new CustomerOrderReceipt
                {
                    OrderId = existingOrder.OrderId,
                    RequestId = request.RequestId,
                    TableNumber = table.TableNumber,
                    Status = existingOrder.Status,
                    TotalAmount = existingOrder.TotalAmount,
                    ReservedUntil =
                        expiry ?? existingOrder.OrderedAt
                };
            }

            // =====================================
            // 5. LOAD MENUS AND RECIPES
            // =====================================

            var menuIds = lines
                .Select(l => l.MenuId)
                .ToList();

            var menus = await _context.Menus
                .AsNoTracking()
                .Where(m => menuIds.Contains(m.MenuId))
                .Include(m => m.Recipe)
                .ThenInclude(r => r!.RecipeItems)
                .ToDictionaryAsync(m => m.MenuId);

            var requirements =
                new Dictionary<int, Dictionary<int, decimal>>();

            decimal totalAmount = 0m;

            const decimal maxAmount =
                9999999999999999.99m;

            // =====================================
            // 6. CALCULATE REQUIRED INGREDIENTS
            // =====================================

            foreach (var line in lines)
            {
                if (!menus.TryGetValue(
                        line.MenuId, out var menu) ||
                    !menu.IsAvailable)
                {
                    throw new OrderReservationException(
                        "A selected menu is unavailable.");
                }

                if (menu.SellingPrice < 0 ||
                    menu.SellingPrice !=
                        line.DisplayedUnitPrice)
                {
                    throw new OrderReservationException(
                        "A menu price has changed. " +
                        "Please review your cart.");
                }

                var recipe = menu.Recipe;

                if (recipe == null ||
                    recipe.YieldQuantity != 1m ||
                    recipe.RecipeItems.Count == 0)
                {
                    throw new OrderReservationException(
                        $"{menu.Name} cannot be ordered.");
                }

                var ingredients =
                    new Dictionary<int, decimal>();

                foreach (var item in recipe.RecipeItems)
                {
                    decimal baseQuantity;

                    try
                    {
                        baseQuantity =
                            await _unitService.ConvertToBaseAsync(
                                item.RawItemId,
                                item.UnitConversionId,
                                item.Quantity);
                    }
                    catch (InvalidOperationException)
                    {
                        throw new OrderReservationException(
                            $"{menu.Name} is temporarily unavailable.");
                    }
                    catch (OverflowException)
                    {
                        throw new OrderReservationException(
                            "Invalid ingredient quantity.");
                    }

                    decimal required =
                        baseQuantity * line.Quantity;

                    if (required <= 0 ||
                        required >
                        UnitConversionService.MaxQuantity)
                    {
                        throw new OrderReservationException(
                            "Ingredient quantity exceeds the limit.");
                    }

                    if (!ingredients.TryAdd(
                            item.RawItemId, required))
                    {
                        throw new OrderReservationException(
                            "Invalid recipe configuration.");
                    }
                }

                requirements.Add(
                    line.MenuId,
                    ingredients);

                totalAmount +=
                    menu.SellingPrice * line.Quantity;

                if (totalAmount > maxAmount)
                {
                    throw new OrderReservationException(
                        "Order total exceeds the supported limit.");
                }
            }

            // =====================================
            // 7. LOAD PHYSICAL STOCK AND BATCHES
            // =====================================

            var rawItemIds = requirements.Values
                .SelectMany(x => x.Keys)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            var inventories = await _context.Inventories
                .AsNoTracking()
                .Where(i =>
                    rawItemIds.Contains(i.RawItemId))
                .ToDictionaryAsync(i => i.RawItemId);

            var batches =
                await _context.SupplierDeliveryItems
                    .AsNoTracking()
                    .Where(b =>
                        rawItemIds.Contains(b.RawItemId))
                    .Include(b => b.SupplierDelivery)
                    .Include(b =>
                        b.OrderIngredientReservations)
                    .ToListAsync();

            DateTime now = DateTime.Now;

            DateOnly today = DateOnly.FromDateTime(now);

            DateTime expiresAt =
                now.AddMinutes(reservationMinutes);

            var availableByBatch =
                new Dictionary<int, decimal>();

            // =====================================
            // 8. VERIFY INVENTORY CONSISTENCY
            // =====================================

            foreach (int rawItemId in rawItemIds)
            {
                decimal physicalStock =
                    inventories.TryGetValue(
                        rawItemId, out var inventory)
                    ? inventory.QuantityOnHand
                    : 0m;

                var rawBatches = batches
                    .Where(b =>
                        b.RawItemId == rawItemId)
                    .ToList();

                decimal batchTotal = rawBatches
                    .Sum(b => b.QuantityRemaining);

                if (physicalStock < 0 ||
                    batchTotal != physicalStock)
                {
                    throw new OrderReservationException(
                        "Stock verification failed. " +
                        "Please contact the cashier.");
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
                        r.RawItemId != rawItemId ||
                        r.QuantityReserved <= 0))
                    {
                        throw new OrderReservationException(
                            "Stock reservation verification failed.");
                    }

                    decimal reserved =
                        activeReservations.Sum(
                            r => r.QuantityReserved);

                    if (batch.QuantityRemaining < 0 ||
                        reserved > batch.QuantityRemaining)
                    {
                        throw new OrderReservationException(
                            "Stock verification failed.");
                    }

                    // Exclude expired batches
                    bool isExpired =
                        batch.ExpiryDate.HasValue &&
                        batch.ExpiryDate.Value < today;

                    availableByBatch[
                        batch.SupplierDeliveryItemId] =
                        isExpired
                        ? 0m
                        : batch.QuantityRemaining - reserved;
                }
            }

            // =====================================
            // 9. CREATE PENDING ORDER
            // =====================================

            var order = new Order
            {
                CafeTableId = table.CafeTableId,

                CreatedByUserId = null,

                ClientRequestId = request.RequestId,

                OrderSource =
                    _configuration["QrOrdering:OrderSource"]
                    ?? "QR",

                OrderedAt = now,

                Status = "Pending",

                TotalAmount = totalAmount
            };

            // =====================================
            // 10. CREATE ORDER ITEMS
            // =====================================

            foreach (var line in lines)
            {
                var menu = menus[line.MenuId];

                var orderItem = new OrderItem
                {
                    MenuId = line.MenuId,
                    Quantity = line.Quantity,
                    UnitPrice = menu.SellingPrice
                };

                order.OrderItems.Add(orderItem);

                // =================================
                // 11. RESERVE INGREDIENTS USING FEFO
                // =================================

                foreach (var requirement in
                    requirements[line.MenuId]
                        .OrderBy(x => x.Key))
                {
                    decimal remainingRequired =
                        requirement.Value;

                    var eligibleBatches = batches
                        .Where(b =>
                            b.RawItemId == requirement.Key &&
                            availableByBatch[
                                b.SupplierDeliveryItemId] > 0)

                        // Earliest expiry first
                        // No-expiry batches last

                        .OrderBy(b => b.ExpiryDate == null)
                        .ThenBy(b => b.ExpiryDate)
                        .ThenBy(b =>
                            b.SupplierDelivery.DeliveredAt)
                        .ThenBy(b =>
                            b.SupplierDeliveryItemId)
                        .ToList();

                    foreach (var batch in eligibleBatches)
                    {
                        int batchId =
                            batch.SupplierDeliveryItemId;

                        decimal available =
                            availableByBatch[batchId];

                        decimal reserveQuantity =
                            Math.Min(
                                remainingRequired,
                                available);

                        if (reserveQuantity <= 0)
                            continue;

                        orderItem
                            .OrderIngredientReservations
                            .Add(
                                new OrderIngredientReservation
                                {
                                    RawItemId =
                                        requirement.Key,

                                    SupplierDeliveryItemId =
                                        batchId,

                                    QuantityReserved =
                                        reserveQuantity,

                                    Status = "Reserved",

                                    ReservedAt = now,

                                    ExpiresAt = expiresAt
                                });

                        // Reduce temporary available stock.
                        // Do not deduct physical stock.

                        availableByBatch[batchId] -=
                            reserveQuantity;

                        remainingRequired -=
                            reserveQuantity;

                        if (remainingRequired == 0)
                            break;
                    }

                    if (remainingRequired > 0)
                    {
                        throw new OrderReservationException(
                            $"Insufficient stock for {menu.Name}. " +
                            "Please reduce your order quantity.");
                    }
                }
            }

            // =====================================
            // 12. SAVE ALL RECORDS TOGETHER
            // =====================================

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // =====================================
            // 13. RETURN ORDER RECEIPT
            // =====================================

            return new CustomerOrderReceipt
            {
                OrderId = order.OrderId,

                RequestId = request.RequestId,

                TableNumber = table.TableNumber,

                Status = order.Status,

                TotalAmount = order.TotalAmount,

                ReservedUntil = expiresAt
            };
        }
    }
}
