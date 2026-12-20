using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business;

// The two tables have independent identity sequences. Never key by a bare batch ID.
internal readonly record struct OrderBatchKey(int? SupplierId, int? FinishedId);

internal sealed class OrderStockBatch
{
    public required OrderBatchKey Key { get; init; }
    public required int RawItemId { get; init; }
    public required DateOnly? ExpiryDate { get; init; }
    public required DateTime Received { get; init; }
    public required decimal UnitCost { get; init; }
    public required decimal Remaining { get; set; }
    public required Action<decimal> WriteRemaining { get; init; }
    public decimal Free { get; set; }
    public bool WholePieces { get; set; }

    public void Deduct(decimal amount)
    {
        if (amount <= 0m || amount > Remaining || (WholePieces && amount % 1m != 0m))
            throw new InvalidOperationException("Invalid batch deduction.");
        Remaining -= amount;
        WriteRemaining(Remaining);
    }

    // Call inside the same serializable transaction as order creation or confirmation.
    public static async Task<List<OrderStockBatch>> LoadAsync(
        CoffeeShopBusinessDbContext db, List<int> ids, DateTime now)
    {
        var products = await db.RawItems.AsNoTracking()
            .Where(r => ids.Contains(r.RawItemId))
            .Select(r => new { r.RawItemId, r.IsActive, r.IsFinishedProduct, r.BaseUnit })
            .ToDictionaryAsync(r => r.RawItemId);
        if (ids.Any(id => !products.TryGetValue(id, out var p) || !p.IsActive))
            throw new InvalidOperationException("Inactive or missing stock item.");

        var supplier = await db.SupplierDeliveryItems.AsTracking()
            .Where(b => ids.Contains(b.RawItemId)).Include(b => b.SupplierDelivery).ToListAsync();
        var finished = await db.FinishedProductBatches.AsTracking()
            .Where(b => ids.Contains(b.RawItemId)).Include(b => b.ProductionBatch).ToListAsync();

        var batches = new List<OrderStockBatch>();
        foreach (var b in supplier)
        {
            batches.Add(new OrderStockBatch {
                Key = new(b.SupplierDeliveryItemId, null), RawItemId = b.RawItemId,
                ExpiryDate = b.ExpiryDate, Received = b.SupplierDelivery.DeliveredAt,
                UnitCost = b.UnitCost, Remaining = b.QuantityRemaining,
                WriteRemaining = value => b.QuantityRemaining = value
            });
        }
        foreach (var b in finished)
        {
            if (b.ProductionBatch.Status != "Completed")
            {
                if (b.QuantityRemaining != 0m)
                    throw new InvalidOperationException("Incomplete production batch has stock.");
                continue;
            }
            if (b.ProductionBatch.OutputRawItemId != b.RawItemId ||
                (!products[b.RawItemId].IsFinishedProduct && b.QuantityRemaining > 0) ||
                b.QuantityRemaining > b.QuantityProduced)
                throw new InvalidOperationException("Invalid finished product batch.");
            batches.Add(new OrderStockBatch {
                Key = new(null, b.FinishedProductBatchId), RawItemId = b.RawItemId,
                ExpiryDate = b.ExpiryDate, Received = b.ProductionBatch.ProducedAt,
                UnitCost = b.UnitCost, Remaining = b.QuantityRemaining,
                WriteRemaining = value => b.QuantityRemaining = value
            });
        }

        var indexed = batches.ToDictionary(b => b.Key);
        foreach (var b in batches)
        {
            b.WholePieces = string.Equals(products[b.RawItemId].BaseUnit, "pcs", StringComparison.OrdinalIgnoreCase);
            if (b.Remaining < 0 || b.UnitCost < 0 || (b.WholePieces && b.Remaining % 1m != 0))
                throw new InvalidOperationException("Invalid stock balance or batch cost.");
            b.Free = b.Remaining;
        }

        // Include malformed reservations pointing at the right batch but the wrong item too.
        var deliveryIds = supplier.Select(b => b.SupplierDeliveryItemId).ToList();
        var productionIds = finished.Select(b => b.FinishedProductBatchId).ToList();
        var active = await db.OrderIngredientReservations.AsNoTracking()
            .Where(r => r.Status == "Reserved" && (!r.ExpiresAt.HasValue || r.ExpiresAt > now) &&
                (ids.Contains(r.RawItemId) ||
                 (r.SupplierDeliveryItemId.HasValue && deliveryIds.Contains(r.SupplierDeliveryItemId.Value)) ||
                 (r.FinishedProductBatchId.HasValue && productionIds.Contains(r.FinishedProductBatchId.Value))))
            .Select(r => new { r.RawItemId, r.SupplierDeliveryItemId, r.FinishedProductBatchId, r.QuantityReserved })
            .ToListAsync();
        foreach (var r in active)
        {
            if (!indexed.TryGetValue(new(r.SupplierDeliveryItemId, r.FinishedProductBatchId), out var b) ||
                b.RawItemId != r.RawItemId || r.QuantityReserved <= 0 || r.QuantityReserved > b.Free ||
                (b.WholePieces && r.QuantityReserved % 1m != 0))
                throw new InvalidOperationException("Invalid active stock reservations.");
            b.Free -= r.QuantityReserved;
        }
        foreach (var b in batches)
            if (b.ExpiryDate < DateOnly.FromDateTime(now)) b.Free = 0m;

        return batches.OrderBy(b => b.ExpiryDate == null).ThenBy(b => b.ExpiryDate)
            .ThenBy(b => b.Key.FinishedId.HasValue)
            .ThenBy(b => b.Key.SupplierId ?? b.Key.FinishedId).ToList();
    }
}
