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
            CustomerCartRequest request,
            int? customerUserId = null,
            bool redeem = false)
        {
            return await PlanAsync(
                request,
                false,
                customerUserId,
                redeem);
        }

        public async Task CheckChoicesAsync(CustomerCartRequest request)
        {
            await PlanAsync(request, true);
        }

        private async Task<CustomerOrderReceipt> PlanAsync(
            CustomerCartRequest request,
            bool preview,
            int? customerUserId = null,
            bool redeem = false)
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

            if (request.Lines == null || request.Lines.Any(l => l == null ||
                    l.MenuId <= 0 || l.ExtraIds == null || l.ExtraIds.Count > 12 ||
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

            if (lines.GroupBy(l => new { l.MenuId, l.SizeId, Extras = string.Join(",", l.ExtraIds.Order()) })
                .Any(g => g.Count() > 1) || lines.GroupBy(l => l.MenuId).Any(g => g.Sum(x => x.Quantity) > 1000))
            {
                throw new OrderReservationException(
                    "Combine identical selections and limit each menu to 1000.");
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

            if (!preview && existingOrder != null)
            {
                if (existingOrder.CafeTableId != table.CafeTableId ||
                    existingOrder.CustomerUserId != customerUserId ||
                    (existingOrder.TotalAmount == 0m) != redeem)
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

            if (redeem)
            {
                if (preview || customerUserId == null)
                {
                    throw new OrderReservationException(
                        "Please sign in to redeem a reward.");
                }

                if (lines.Count != 1 ||
                    lines[0].Quantity != 1 ||
                    lines[0].SizeId != 0 ||
                    lines[0].ExtraIds.Count != 0)
                {
                    throw new OrderReservationException(
                        "Select one standard menu item without extras.");
                }

                await LoyaltyService.ValidateRewardAsync(
                    _context,
                    customerUserId.Value);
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
                .Include(m => m.LinkedRawItem)
                .Include(m => m.Recipe)
                .ThenInclude(r => r!.RecipeItems)
                .ToDictionaryAsync(m => m.MenuId);

            var selections = lines.SelectMany(l => l.ExtraIds.Append(l.SizeId)).Where(x => x != 0).Distinct().ToList();
            var options = selections.Count == 0 ? new Dictionary<int, MenuOption>() : await _context.MenuOptions.AsNoTracking()
                .Include(o => o.Parts).ThenInclude(p => p.RawItem)
                .Where(o => o.Enabled && selections.Contains(o.MenuOptionId) && menuIds.Contains(o.MenuId))
                .ToDictionaryAsync(o => o.MenuOptionId);
            var plans = new Dictionary<CustomerCartLine, ChoicePlan>();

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

                if (menu.SellingPrice <= 0)
                {
                    throw new OrderReservationException(
                        "A menu price has changed. " +
                        "Please review your cart.");
                }

                var ingredients = new Dictionary<int, decimal>();
                if (menu.MenuType == MenuTypes.FinishedProduct ||
                    menu.MenuType == MenuTypes.PurchasedProduct)
                {
                    if (menu.Recipe != null || menu.LinkedRawItemId is not int linkedId ||
                        menu.LinkedRawItem is not { IsActive: true, IsFinishedProduct: true } ||
                        menu.QuantityPerSale is not decimal perSale || perSale <= 0 ||
                        decimal.Round(perSale, 3) != perSale ||
                        perSale > UnitConversionService.MaxQuantity / line.Quantity ||
                        (string.Equals(menu.LinkedRawItem.BaseUnit, "pcs", StringComparison.OrdinalIgnoreCase)
                         && perSale % 1m != 0))
                        throw new OrderReservationException("A selected product is unavailable.");
                    ingredients.Add(linkedId, perSale * line.Quantity);
                }
                else if (menu.MenuType == MenuTypes.MadeToOrder)
                {
                    var recipe = menu.Recipe;

                    if (recipe == null ||
                        recipe.YieldQuantity != 1m ||
                        recipe.RecipeItems.Count == 0)
                    {
                        throw new OrderReservationException(
                            $"{menu.Name} cannot be ordered.");
                    }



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

                }
                else
                    throw new OrderReservationException("Unknown menu type.");

                // ==========================================
                // NORMAL ORDER AND FREE REWARD CALCULATION
                // ==========================================

                ChoicePlan plan;

                if (redeem)
                {
                    if (preview ||
                        customerUserId == null ||
                        lines.Count != 1 ||
                        line.Quantity != 1 ||
                        line.SizeId != 0 ||
                        line.ExtraIds.Count != 0)
                    {
                        throw new OrderReservationException(
                            "Invalid reward selection.");
                    }

                    if (menu.SellingPrice <= 0)
                    {
                        throw new OrderReservationException(
                            "Invalid menu price.");
                    }

                    await LoyaltyService.ValidateRewardAsync(
                        _context,
                        customerUserId.Value);

                    // Free item with original stock requirements
                    plan = new ChoicePlan(
                        0m,
                        "Coffee Club - Free Reward",
                        ingredients
                    );
                }
                else
                {
                    // Normal paid order
                    plan = ChoicePlanner.Apply(
                        menu,
                        line,
                        ingredients,
                        options);
                }

                plans.Add(line, plan);

                totalAmount += plan.Price * line.Quantity;

                if (totalAmount > maxAmount)
                {
                    throw new OrderReservationException(
                        "Order total exceeds the supported limit.");
                }
            }

            // =====================================
            // 7. LOAD PHYSICAL STOCK AND BATCHES
            // =====================================

            var rawItemIds = plans.Values
                .SelectMany(x => x.Required.Keys)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            var inventories = await _context.Inventories
                .AsNoTracking()
                .Where(i =>
                    rawItemIds.Contains(i.RawItemId))
                .ToDictionaryAsync(i => i.RawItemId);

            var now = DateTime.Now;
            var expiresAt = now.AddMinutes(reservationMinutes);
            List<OrderStockBatch> batches;
            try
            {
                batches = await OrderStockBatch.LoadAsync(_context, rawItemIds, now);
            }
            catch (InvalidOperationException)
            {
                throw new OrderReservationException("Stock verification failed. Please contact the cashier.");
            }
            var pool = batches.ToLookup(b => b.RawItemId);
            foreach (var id in rawItemIds)
            {
                if (!inventories.TryGetValue(id, out var inventory) ||
                    inventory.QuantityOnHand != pool[id].Sum(b => b.Remaining))
                    throw new OrderReservationException("Stock verification failed. Please contact the cashier.");
            }

            var order = new Order
            {
                CafeTableId = table.CafeTableId,

                CreatedByUserId = null,

                CustomerUserId = customerUserId,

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
                    UnitPrice = plans[line].Price,
                    OptionSummary = plans[line].Summary
                };

                order.OrderItems.Add(orderItem);

                // =================================
                // 11. RESERVE INGREDIENTS USING FEFO
                // =================================

                foreach (var requirement in
                    plans[line].Required
                        .OrderBy(x => x.Key))
                {
                    decimal remainingRequired =
                        requirement.Value;

                    // All order lines share one mutable FEFO pool. Only Free changes here.
                    foreach (var batch in pool[requirement.Key])
                    {
                        var amount = Math.Min(remainingRequired, batch.Free);
                        if (amount <= 0) continue;
                        if (batch.WholePieces && amount % 1m != 0)
                            throw new OrderReservationException("A product requires whole pieces.");
                        orderItem.OrderIngredientReservations.Add(new OrderIngredientReservation
                        {
                            RawItemId = requirement.Key,
                            SupplierDeliveryItemId = batch.Key.SupplierId,
                            FinishedProductBatchId = batch.Key.FinishedId,
                            QuantityReserved = amount,
                            Status = "Reserved",
                            ReservedAt = now,
                            ExpiresAt = expiresAt
                        });
                        batch.Free -= amount;
                        remainingRequired -= amount;
                        if (remainingRequired == 0) break;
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

            var saveTime = DateTime.Now;
            if (saveTime >= expiresAt || saveTime.Date != now.Date)
                throw new OrderReservationException("Stock check timed out. Please try again.");
            if (preview)
            {
                await transaction.CommitAsync();
                return new CustomerOrderReceipt { TotalAmount = totalAmount };
            }
            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            if (redeem)
            {
                await LoyaltyService.RedeemAsync(
                    _context,
                    customerUserId!.Value,
                    order.OrderId);

                await _context.SaveChangesAsync();
            }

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