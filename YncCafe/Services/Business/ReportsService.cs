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
        var payments = await cohort.Select(p => new { p.PaymentId, p.OrderId, p.Amount, p.Method, p.BankingProvider, p.PaidAt }).ToListAsync(ct);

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
                    p.Method, p.BankingProvider,
                    r.RefundedAt
                })
            .ToListAsync(ct);

        static string Channel(string method,string? provider) =>
            method=="MobileBanking" ? (string.IsNullOrWhiteSpace(provider) ? "Mobile banking" : "Mobile · "+provider.Trim()) : method;
        var methods = payments.Select(p => Channel(p.Method,p.BankingProvider)).Concat(refundMovements.Select(r => Channel(r.Method,r.BankingProvider))).Distinct()
            .OrderBy(x => x).Select(m => new MethodReport(m,
                payments.Where(p => Channel(p.Method,p.BankingProvider) == m).Sum(p => p.Amount),
                refundMovements.Where(r => Channel(r.Method,r.BankingProvider) == m).Sum(r => r.Amount),
                payments.Count(p => Channel(p.Method,p.BankingProvider) == m))).ToList();
        // Both dates were constrained to non-null by the SQL predicates.
        var grossDays = payments.GroupBy(p => Convert.ToDateTime(p.PaidAt).Date).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var refundDays = refundMovements.GroupBy(r => Convert.ToDateTime(r.RefundedAt).Date).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        var days = Enumerable.Range(0, (to - from).Days + 1).Select(i => from.AddDays(i))
            .Select(d => new DailyReport(d, grossDays.GetValueOrDefault(d), refundDays.GetValueOrDefault(d))).ToList();

        // Order-cohort margin: payments in range, related refunds and costs before end.
        var linked = await (from r in refundQuery
            join p in cohort on r.PaymentId equals p.PaymentId
            where r.RefundedAt < end
            select new { p.OrderId, p.PaymentId, r.Amount, r.RefundScope, r.OrderItemId }).ToListAsync(ct);
        var cohortRefunds = linked.Sum(r=>r.Amount);
        var orderIds = cohort.Select(p => p.OrderId).Distinct();
        var costRows = await db.InventoryTransactions.AsNoTracking()
            .Where(t => t.OrderId.HasValue && orderIds.Contains(t.OrderId.Value) && t.CreatedAt < end &&
                (t.TransactionType == "OrderConsumption" || t.TransactionType == "RefundRestock"))
            .Select(t => new { t.OrderId, t.OrderItemId, t.TransactionType, t.QuantityChange, t.UnitCost }).ToListAsync(ct);
        var lines = await db.OrderItems.AsNoTracking().Where(i=>orderIds.Contains(i.OrderId))
            .Select(i=>new { i.OrderId, i.OrderItemId, i.MenuId, i.Menu.Name, i.Quantity,
                Sales=i.Subtotal ?? i.Quantity*i.UnitPrice }).ToListAsync(ct);
        var byOrder=lines.ToLookup(i=>i.OrderId);
        var movements=costRows.ToLookup(t=>t.OrderId);
        var byLine=costRows.ToLookup(t=>t.OrderItemId);
        var backs=linked.ToLookup(r=>r.OrderId);
        var paidByOrder=payments.ToLookup(p=>p.OrderId);
        var invalidCost=new HashSet<int>();
        var invalidSplit=new HashSet<int>();
        foreach(var group in paidByOrder)
        {
            int id=group.Key;
            var items=byOrder[id].ToDictionary(i=>i.OrderItemId);
            if (group.Count()!=1 || items.Count==0 ||
                movements[id].Any(t=>!t.OrderItemId.HasValue || !items.ContainsKey(t.OrderItemId.Value) ||
                    t.UnitCost==null || t.UnitCost<0 ||
                    (t.TransactionType=="OrderConsumption" ? t.QuantityChange>=0 : t.QuantityChange<=0)) ||
                items.Keys.Any(k=>!byLine[k].Any(t=>t.TransactionType=="OrderConsumption") ||
                    byLine[k].Sum(t=>-t.QuantityChange*(t.UnitCost??0m))<0))
                invalidCost.Add(id);

            // Only split an exact full-order refund or an exact menu-line refund.
            var total=items.Values.Sum(i=>i.Sales);
            if (group.Count()!=1 || total!=group.Sum(p=>p.Amount) || backs[id].Count()>1 ||
                backs[id].Any(r=>r.RefundScope=="FullOrder" ? r.Amount!=total || r.OrderItemId.HasValue :
                    r.RefundScope!="MenuItem" || !r.OrderItemId.HasValue ||
                    !items.TryGetValue(r.OrderItemId.Value,out var line) || line.Sales!=r.Amount))
                invalidSplit.Add(id);
        }
        int missing=invalidCost.Count;
        decimal? cohortCost=missing==0 ? costRows.Sum(t=>-t.QuantityChange*(t.UnitCost??0m)) : null;
        var collections=payments.OrderBy(p=>p.PaidAt).ThenBy(p=>p.PaymentId).Select(p=>new CollectionRow(
            p.PaymentId,p.OrderId,p.PaidAt!.Value,p.Method,p.BankingProvider,p.Amount,
            backs[p.OrderId].Where(r=>r.PaymentId==p.PaymentId).Sum(r=>r.Amount),
            invalidCost.Contains(p.OrderId) ? null : movements[p.OrderId].Sum(t=>-t.QuantityChange*(t.UnitCost??0m)))).ToList();
        var profits=lines.GroupBy(i=>new { i.MenuId,i.Name }).Select(g=>new MenuProfit(
            g.Key.MenuId,g.Key.Name,g.Sum(i=>(long)i.Quantity),g.Sum(i=>i.Sales),
            g.Any(i=>invalidSplit.Contains(i.OrderId)) ? null :
                g.Sum(i=>backs[i.OrderId].Any(r=>r.RefundScope=="FullOrder" || r.OrderItemId==i.OrderItemId) ? i.Sales : 0m),
            g.Any(i=>invalidCost.Contains(i.OrderId)) ? null :
                g.Sum(i=>byLine[i.OrderItemId].Sum(t=>-t.QuantityChange*(t.UnitCost??0m)))))
            .OrderByDescending(x=>x.Profit).ThenBy(x=>x.Name).ToList();
        var menus=profits.OrderByDescending(x=>x.Units).ThenBy(x=>x.Name)
            .Select(x=>new MenuReport(x.Name,x.Units,x.Sales)).ToList();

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
        var refundList=refundMovements.OrderByDescending(r=>r.RefundedAt).ThenByDescending(r=>r.RefundId)
            .Select(r=>new RefundReport(r.RefundId,r.PaymentId,Channel(r.Method,r.BankingProvider),r.Amount,Convert.ToDateTime(r.RefundedAt))).ToList();
        return new ReportsViewModel { From = from, To = to, Days = days, Methods = methods, Menus = menus,
            Profits=profits, Collections=collections, AllRefunds=refundList,
            RefundCount=refundList.Count, RecentRefunds=refundList.Take(100).ToList(), CohortRefunds = cohortRefunds, CohortCost = cohortCost, MissingCostOrders = missing,
            Inventory = inventory, Expiring = expiring, ExpiredCount = expiry.Count(b => b.ExpiryDate!.Value < today),
            ExpiringCount = expiry.Count(b => b.ExpiryDate!.Value >= today),
            Suppliers = purchaseRows.OrderByDescending(x => x.Total).Select(x => new SupplierReport(x.Name, x.Deliveries, x.Total)).ToList() };
    }
}
