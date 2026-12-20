using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business;

public sealed class ReportsService(CoffeeShopBusinessDbContext db)
{
    public async Task<ReportsViewModel> GetAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        from = from.Date; to = to.Date;
        if (from > to || (to - from).Days > 365 || to == DateTime.MaxValue.Date)
            throw new ArgumentException("Choose a valid range of up to 366 days.");
        var end = to.AddDays(1);
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var warning = today.AddDays(3);

        var paid = db.Payments.AsNoTracking().Where(p =>
            p.Status == "Paid" || p.Status == "PartiallyRefunded" || p.Status == "Refunded");
        var cohort = paid.Where(p => p.PaidAt >= from && p.PaidAt < end);
        var payments = await cohort.Select(p => new { p.PaymentId, p.OrderId, p.Amount, p.Method, p.PaidAt }).ToListAsync(ct);

        var refundQuery = db.Refunds
            .AsNoTracking()
            .Where(r => r.Status == "Completed");

        var refundMovements = await refundQuery
            .Where(r =>
                r.RefundedAt >= from &&
                r.RefundedAt < end)
            .Join(
                paid,
                r => r.PaymentId,
                p => p.PaymentId,
                (r, p) => new
                {
                    r.RefundId,
                    r.PaymentId,
                    r.Amount,
                    p.Method,
                    r.RefundedAt
                })
            .ToListAsync(ct);

        var methods = payments.Select(p => p.Method).Concat(refundMovements.Select(r => r.Method)).Distinct()
            .OrderBy(x => x).Select(m => new MethodReport(m,
                payments.Where(p => p.Method == m).Sum(p => p.Amount),
                refundMovements.Where(r => r.Method == m).Sum(r => r.Amount),
                payments.Count(p => p.Method == m))).ToList();
        // Both dates were constrained to non-null by the SQL predicates.
        var grossDays = payments.GroupBy(p => Convert.ToDateTime(p.PaidAt).Date).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var refundDays = refundMovements.GroupBy(r => Convert.ToDateTime(r.RefundedAt).Date).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        var days = Enumerable.Range(0, (to - from).Days + 1).Select(i => from.AddDays(i))
            .Select(d => new DailyReport(d, grossDays.GetValueOrDefault(d), refundDays.GetValueOrDefault(d))).ToList();

        // Order-cohort margin: payments in range, related refunds and costs before end.
        var cohortRefunds = await (from r in refundQuery
            join p in cohort on r.PaymentId equals p.PaymentId
            where r.RefundedAt < end
            select (decimal?)r.Amount).SumAsync(ct) ?? 0m;
        var orderIds = cohort.Select(p => p.OrderId).Distinct();
        var costRows = await db.InventoryTransactions.AsNoTracking()
            .Where(t => t.OrderId.HasValue && orderIds.Contains(t.OrderId.Value) && t.CreatedAt < end &&
                (t.TransactionType == "OrderConsumption" || t.TransactionType == "RefundRestock"))
            .Select(t => new { t.OrderId, t.TransactionType, t.QuantityChange, t.UnitCost }).ToListAsync(ct);
        var costs = costRows.ToLookup(t => t.OrderId);
        var missing = payments.Select(p => p.OrderId).Distinct().Count(id =>
            !costs[id].Any(t => t.TransactionType == "OrderConsumption") ||
            costs[id].Any(t => t.UnitCost == null || t.UnitCost < 0 ||
                (t.TransactionType == "OrderConsumption" && t.QuantityChange >= 0) ||
                (t.TransactionType == "RefundRestock" && t.QuantityChange <= 0)) ||
            costs[id].Sum(t => -t.QuantityChange * (t.UnitCost ?? 0m)) < 0m);
        decimal? cohortCost = missing == 0 ? costRows.Sum(t => -t.QuantityChange * (t.UnitCost ?? 0m)) : null;
        var menuRows = await db.OrderItems.AsNoTracking().Where(i => orderIds.Contains(i.OrderId))
            .GroupBy(i => new { i.MenuId, i.Menu.Name })
            .Select(g => new { g.Key.Name, Cups = g.Sum(i => (long)i.Quantity), Gross = g.Sum(i => i.Quantity * i.UnitPrice) })
            .OrderByDescending(x => x.Cups).ThenBy(x => x.Name).ToListAsync(ct);
        var menus = menuRows.Select(x => new MenuReport(x.Name, x.Cups, x.Gross)).ToList();

        var raw = await db.RawItems.AsNoTracking().Select(r => new { r.RawItemId, r.Name, r.BaseUnit, r.ReorderLevel, r.IsActive,
            Physical = r.Inventory == null ? 0m : r.Inventory.QuantityOnHand }).OrderBy(r => r.Name).ToListAsync(ct);
        var batches = await db.SupplierDeliveryItems.AsNoTracking().Select(b => new {
            Supplier = (int?)b.SupplierDeliveryItemId, Finished = (int?)null, b.RawItemId,
            b.BatchNumber, b.QuantityRemaining, b.ExpiryDate }).ToListAsync(ct);
        batches.AddRange(await db.FinishedProductBatches.AsNoTracking()
            .Where(b => b.ProductionBatch.Status == "Completed").Select(b => new {
                Supplier = (int?)null, Finished = (int?)b.FinishedProductBatchId, b.RawItemId,
                BatchNumber = (string?)b.ProductionBatch.BatchNumber, b.QuantityRemaining,
                ExpiryDate = (DateOnly?)b.ExpiryDate }).ToListAsync(ct));
        var reservations = await db.OrderIngredientReservations.AsNoTracking()
            .Where(r => r.Status == "Reserved" && (r.ExpiresAt == null || r.ExpiresAt > now))
            .GroupBy(r => new { r.SupplierDeliveryItemId, r.FinishedProductBatchId })
            .Select(g => new { g.Key.SupplierDeliveryItemId, g.Key.FinishedProductBatchId,
                Quantity = g.Sum(r => r.QuantityReserved) }).ToListAsync(ct);
        var reserved = reservations.ToDictionary(x =>
            new OrderBatchKey(x.SupplierDeliveryItemId, x.FinishedProductBatchId), x => x.Quantity);
        var byRaw = batches.ToLookup(b => b.RawItemId);
        var inventory = raw.Select(r => {
            var all = byRaw[r.RawItemId];
            var usable = all.Where(b => b.ExpiryDate == null || b.ExpiryDate.Value >= today).ToList();
            return new InventoryReport(r.Name, r.BaseUnit, r.Physical, all.Sum(b => b.QuantityRemaining),
                usable.Sum(b => b.QuantityRemaining), usable.Sum(b => reserved.GetValueOrDefault(new OrderBatchKey(b.Supplier, b.Finished))), r.ReorderLevel, r.IsActive);
        }).ToList();
        var rawLookup = raw.ToDictionary(r => r.RawItemId);
        var expiry = batches.Where(b => b.QuantityRemaining > 0 && b.ExpiryDate.HasValue && b.ExpiryDate.Value <= warning)
            .OrderBy(b => b.ExpiryDate).ThenBy(b => b.Supplier).ThenBy(b => b.Finished).ToList();
        var expiring = expiry.Take(100).Select(b => new ExpiryReport(rawLookup[b.RawItemId].Name, b.BatchNumber,
            rawLookup[b.RawItemId].BaseUnit, b.QuantityRemaining, b.ExpiryDate!.Value, b.ExpiryDate.Value.DayNumber - today.DayNumber)).ToList();
        var purchaseRows = await db.SupplierDeliveryItems.AsNoTracking()
            .Where(b => b.SupplierDelivery.DeliveredAt >= from && b.SupplierDelivery.DeliveredAt < end)
            .GroupBy(b => new { b.SupplierDelivery.SupplierId, b.SupplierDelivery.Supplier.Name })
            .Select(g => new { g.Key.Name, Deliveries = g.Select(b => b.SupplierDeliveryId).Distinct().Count(),
                Total = g.Sum(b => b.LineTotal ?? b.QuantityReceived * b.UnitCost) }).ToListAsync(ct);
        return new ReportsViewModel { From = from, To = to, Days = days, Methods = methods, Menus = menus,
            RefundCount = refundMovements.Count, RecentRefunds = refundMovements.OrderByDescending(r => r.RefundedAt).ThenByDescending(r => r.RefundId).Take(100).Select(r => new RefundReport(r.RefundId, r.PaymentId, r.Method, r.Amount, Convert.ToDateTime(r.RefundedAt))).ToList(), CohortRefunds = cohortRefunds, CohortCost = cohortCost, MissingCostOrders = missing,
            Inventory = inventory, Expiring = expiring, ExpiredCount = expiry.Count(b => b.ExpiryDate!.Value < today),
            ExpiringCount = expiry.Count(b => b.ExpiryDate!.Value >= today),
            Suppliers = purchaseRows.OrderByDescending(x => x.Total).Select(x => new SupplierReport(x.Name, x.Deliveries, x.Total)).ToList() };
    }
}
