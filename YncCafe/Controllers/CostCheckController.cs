using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CostCheckController(CoffeeShopBusinessDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? deliveryItemId, int? orderId, decimal? trialTotal, CancellationToken ct)
    {
        var vm = new CostCheckViewModel { DeliveryItemId = deliveryItemId, OrderId = orderId, TrialTotal = trialTotal };
        if (deliveryItemId is <= 0 || orderId is <= 0 || trialTotal is <= 0 or > 9999999999999999.99m ||
            (trialTotal.HasValue && decimal.Round(trialTotal.Value, 2) != trialTotal.Value))
            ModelState.AddModelError("", "Use positive IDs and a positive total with at most two decimal places.");
        if (!ModelState.IsValid || !deliveryItemId.HasValue) return View(vm);
        var d = await db.SupplierDeliveryItems.AsNoTracking().Include(x => x.RawItem)
            .SingleOrDefaultAsync(x => x.SupplierDeliveryItemId == deliveryItemId.Value, ct);
        if (d == null || d.QuantityReceived <= 0)
        {
            ModelState.AddModelError("", "Delivery item not found or invalid quantity.");
            return View(vm);
        }
        vm.Item = d.RawItem.Name;
        vm.Unit = d.RawItem.BaseUnit;
        vm.Received = d.QuantityReceived;
        vm.RecordedRate = d.UnitCost;
        var usage = await db.Set<ProductionBatchItem>().AsNoTracking()
            .Where(x => x.SupplierDeliveryItemId == d.SupplierDeliveryItemId && x.RawItemId == d.RawItemId)
            .GroupBy(x => x.ProductionBatchId)
            .Select(g => new { Id = g.Key, Used = g.Sum(i => i.QuantityUsed), Cost = g.Sum(i => i.TotalCost) })
            .ToListAsync(ct);
        if (usage.Any(x => x.Used <= 0) || usage.Sum(x => x.Used) > d.QuantityReceived)
        {
            ModelState.AddModelError("", "Verify delivery quantities before calculating.");
            return View(vm);
        }
        var ids = usage.Select(u => u.Id).ToArray();
        var outputs = await (from f in db.FinishedProductBatches.AsNoTracking()
            join r in db.RawItems on f.RawItemId equals r.RawItemId
            where ids.Contains(f.ProductionBatchId) && f.ProductionBatch.Status == "Completed"
            select new { f.ProductionBatchId, f.FinishedProductBatchId, f.ProductionBatch.BatchNumber,
                f.ProductionBatch.ActualTotalCost, f.ProductionBatch.ActualQuantity,
                f.QuantityRemaining, f.QuantityProduced, r.Name }).ToListAsync(ct);
        if (orderId.HasValue)
        {
            vm.OrderTotal = await db.Orders.AsNoTracking().Where(o => o.OrderId == orderId.Value)
                .Select(o => (decimal?)o.TotalAmount).SingleOrDefaultAsync(ct);
            if (!vm.OrderTotal.HasValue) ModelState.AddModelError("", "Order not found.");
        }
        var moves = await db.InventoryTransactions.AsNoTracking()
            .Where(t => orderId.HasValue && t.OrderId == orderId && t.TransactionType == "OrderConsumption")
            .Select(t => new { t.FinishedProductBatchId, t.QuantityChange, t.UnitCost }).ToListAsync(ct);
        if (moves.Count > 0 && moves.All(m => m.UnitCost is >= 0 && m.QuantityChange < 0))
            vm.LedgerCost = moves.Sum(m => -m.QuantityChange * m.UnitCost!.Value);

        foreach (var f in outputs)
        {
            if (f.ActualQuantity <= 0 || f.QuantityProduced != f.ActualQuantity ||
                outputs.Count(x => x.ProductionBatchId == f.ProductionBatchId) != 1)
            {
                ModelState.AddModelError("", $"Check the output mapping for batch {f.BatchNumber}.");
                continue;
            }
            var u = usage.Single(x => x.Id == f.ProductionBatchId);
            var trial = f.ActualTotalCost - u.Cost + u.Used * vm.TrialRate;
            var selected = moves.Where(m => m.FinishedProductBatchId == f.FinishedProductBatchId).ToList();
            decimal? count = selected.Count == 0 ? null : selected.Sum(m => -m.QuantityChange);
            var other = moves.Where(m => m.FinishedProductBatchId != f.FinishedProductBatchId)
                .Sum(m => -m.QuantityChange * m.UnitCost);
            var trialOrder = vm.LedgerCost.HasValue ? other + count * (trial / f.ActualQuantity) : null;
            vm.Rows.Add(new CostCheckRow(f.FinishedProductBatchId, f.BatchNumber, f.Name, u.Used,
                f.ActualTotalCost, f.ActualQuantity, f.QuantityRemaining, trial, count, trialOrder,
                vm.LedgerCost.HasValue ? other + count * (f.ActualTotalCost / f.ActualQuantity) : null));
        }
        return View(vm);
    }
}
