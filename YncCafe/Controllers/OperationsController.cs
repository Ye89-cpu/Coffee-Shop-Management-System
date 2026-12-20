using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OperationsController(CoffeeShopBusinessDbContext db,
    ReportsService reports, InventoryService inventory) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, int? orderId, CancellationToken ct)
    {
        var first = from?.Date ?? DateTime.Today.AddDays(-6);
        var last = to?.Date ?? DateTime.Today;
        if (!ModelState.IsValid || first > last || (last - first).Days > 365 ||
            last == DateTime.MaxValue.Date || orderId is <= 0)
            return BadRequest("Choose up to 366 days and a positive order number.");
        var end = last.AddDays(1);
        var sales = await reports.GetAsync(first, last, ct);
        var batches = await (from b in db.FinishedProductBatches.AsNoTracking()
            join r in db.RawItems on b.RawItemId equals r.RawItemId
            let p = b.ProductionBatch
            where p.Status == "Completed" && p.ProducedAt >= first && p.ProducedAt < end
            orderby p.ProducedAt descending, b.FinishedProductBatchId descending
            select new ProductionSummaryRow(p.BatchNumber, p.ProducedAt, r.Name, r.BaseUnit,
                p.ExpectedQuantity, b.QuantityProduced, b.QuantityRemaining, p.EstimatedTotalCost,
                p.ActualTotalCost, b.UnitCost, b.ExpiryDate)).ToListAsync(ct);

        var snapshot = await inventory.GetDashboardAsync();
        var balances = snapshot.Items.Select(i => new BalanceRow(i.Name, i.BaseUnit,
            i.PhysicalStock, i.SupplierStock, i.ProductionStock, i.ExpiredStock, i.ReservedStock,
            i.AvailableStock, i.HasStockMismatch, i.IsActive))
            .OrderByDescending(i => i.NeedsReview).ThenBy(i => i.Item).ToList();
        OrderAudit? audit = null;
        if (orderId is int id)
        {
            var order = await db.Orders.AsNoTracking().Where(o => o.OrderId == id)
                .Select(o => new { o.Status, o.TotalAmount }).SingleOrDefaultAsync(ct);
            if (order != null)
            {
                var moves = await db.InventoryTransactions.AsNoTracking()
                    .Where(t => t.OrderId == id &&
                        (t.TransactionType == "OrderConsumption" || t.TransactionType == "RefundRestock"))
                    .OrderBy(t => t.InventoryTransactionId)
                    .Select(t => new { t.OrderItemId, t.RawItemId, t.RawItem.Name, t.RawItem.BaseUnit,
                        t.SupplierDeliveryItemId, t.FinishedProductBatchId, t.TransactionType,
                        t.QuantityChange, t.UnitCost, t.TotalQuantityBefore, t.TotalQuantityAfter })
                    .ToListAsync(ct);
                var lines = moves.Select(t => new OrderMovement(t.Name,
                    t.FinishedProductBatchId.HasValue ? $"Production #{t.FinishedProductBatchId}" :
                    $"Supplier #{t.SupplierDeliveryItemId}", t.TransactionType, t.QuantityChange,
                    t.BaseUnit, t.UnitCost, t.TotalQuantityBefore, t.TotalQuantityAfter)).ToList();
                var held = await db.OrderIngredientReservations.AsNoTracking()
                    .Where(r => r.OrderItem.OrderId == id && r.Status == "Consumed")
                    .Select(r => new { r.OrderItemId, r.RawItemId, r.SupplierDeliveryItemId,
                        r.FinishedProductBatchId, r.QuantityReserved }).ToListAsync(ct);
                var consumed = moves.Where(t => t.TransactionType == "OrderConsumption").ToList();
                var itemCount = await db.OrderItems.CountAsync(i => i.OrderId == id, ct);
                bool complete = itemCount > 0 && held.Select(r => r.OrderItemId).Distinct().Count() == itemCount &&
                    held.Count == consumed.Count && held.All(r => consumed.Count(t =>
                        t.OrderItemId == r.OrderItemId && t.RawItemId == r.RawItemId &&
                        t.SupplierDeliveryItemId == r.SupplierDeliveryItemId &&
                        t.FinishedProductBatchId == r.FinishedProductBatchId &&
                        -t.QuantityChange == r.QuantityReserved) == 1) &&
                    moves.All(t => t.UnitCost is >= 0 &&
                        t.SupplierDeliveryItemId.HasValue != t.FinishedProductBatchId.HasValue &&
                        t.TotalQuantityBefore + t.QuantityChange == t.TotalQuantityAfter &&
                        (t.TransactionType == "OrderConsumption" ? t.QuantityChange < 0 : t.QuantityChange > 0));
                audit = new OrderAudit(id, order.Status, order.TotalAmount, lines, complete);
            }
        }
        return View(new OperationsViewModel(sales, batches, balances, orderId, audit));
    }
}
