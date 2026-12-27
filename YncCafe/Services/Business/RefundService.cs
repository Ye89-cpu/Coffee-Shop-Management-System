using System.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;
namespace CoffeeShopTestDb.Services.Business;

public class RefundService(CoffeeShopBusinessDbContext db)
{
    private static void Require(bool ok, string message)
    { if (!ok) throw new InvalidOperationException(message); }

    private async Task<Payment> PaymentAsync(int id) =>
        await db.Payments.Include(p => p.Order).SingleOrDefaultAsync(p => p.PaymentId == id)
        ?? throw new InvalidOperationException("Payment not found.");

    private static void Eligible(Payment p) => Require(p.Order.Status == "Completed" &&
        (p.Status == "Paid" || p.Status == "PartiallyRefunded") && p.Amount > 0 &&
        (p.Method == "Cash" || p.Method == "MobileBanking"), "Payment is not refundable.");

    private async Task<Refund> RefundAsync(int id) =>
        await db.Refunds.SingleOrDefaultAsync(r => r.RefundId == id)
        ?? throw new InvalidOperationException("Refund not found.");

    public async Task RequestAsync(int paymentId, decimal amount, string? reason, Guid requestId, int staffId)
    {
        reason = reason?.Trim();
        Require(amount > 0 && amount <= 9999999999999999.99m && decimal.Round(amount,2) == amount, "Invalid refund amount.");
        Require(!string.IsNullOrWhiteSpace(reason) && reason.Length <= 500 && requestId != Guid.Empty, "Enter a valid reason and request ID.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var p = await PaymentAsync(paymentId);
        var prior = await db.Refunds.SingleOrDefaultAsync(r => r.ClientRequestId == requestId);
        if (prior != null)
        {
            Require(prior.PaymentId == paymentId && prior.RequestedByUserId == staffId && prior.Amount == amount && prior.Reason == reason, "Request ID already used.");
            await tx.CommitAsync(); return;
        }
        Eligible(p);
        var held = await db.Refunds.Where(r => r.PaymentId == paymentId &&
            (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Completed")).SumAsync(r => r.Amount);
        Require(amount <= p.Amount - held, "Refund limit exceeded.");
        db.Refunds.Add(new Refund { PaymentId = paymentId, Amount = amount, Reason = reason!,
            Status = "Pending", RequestedAt = DateTime.Now, RequestedByUserId = staffId,
            ProcessedByUserId = staffId, ClientRequestId = requestId });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public async Task ReviewAsync(int refundId, bool approve, string? note, int adminId)
    {
        note = note?.Trim();
        Require((note?.Length ?? 0) <= 500 && (approve || !string.IsNullOrWhiteSpace(note)), "Rejection requires a reason (max 500 characters).");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await RefundAsync(refundId);
        Require(r.Status == "Pending", "Only pending refunds can be reviewed.");
        Require(r.RequestedByUserId.HasValue && r.RequestedByUserId != adminId, "A different Admin must review this request; legacy requests require reconciliation.");
        var p = await PaymentAsync(r.PaymentId);
        if (approve)
        {
            Eligible(p);
            var total = await db.Refunds.Where(x => x.PaymentId == p.PaymentId &&
                (x.Status == "Pending" || x.Status == "Approved" || x.Status == "Completed")).SumAsync(x => x.Amount);
            Require(total <= p.Amount, "Refund limit exceeded.");
        }
        r.Status = approve ? "Approved" : "Rejected";
        r.ReviewedByUserId = adminId; r.ReviewedAt = DateTime.Now; r.ReviewNote = note;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    // Claim before returning any money. No automatic claim reset: reconcile uncertain payouts manually.
    public async Task ClaimAsync(int refundId, int staffId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await RefundAsync(refundId);
        Require(r.Status == "Approved" && r.ReviewedByUserId.HasValue && r.RequestedByUserId.HasValue && r.ReviewedByUserId != r.RequestedByUserId, "Refund is not approved.");
        Eligible(await PaymentAsync(r.PaymentId));
        Require(!r.PayoutStartedByUserId.HasValue, "Payout already claimed. Do not return money again.");
        r.PayoutStartedByUserId = staffId; r.PayoutStartedAt = DateTime.Now;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public async Task CompleteAsync(int refundId, string? reference, bool verified, int staffId)
    {
        reference = reference?.Trim();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await RefundAsync(refundId);
        if (r.Status == "Completed") { await tx.CommitAsync(); return; }
        Require(r.Status == "Approved" && r.ReviewedByUserId.HasValue && r.PayoutStartedByUserId == staffId, "Claimed approved refund required.");
        Require(verified, "Confirm money has actually been returned.");
        var p = await PaymentAsync(r.PaymentId); Eligible(p);
        if (p.Method == "MobileBanking")
        {
            Require(!string.IsNullOrWhiteSpace(reference) && reference.Length <= 100, "Enter outgoing transfer reference.");
            Require(!string.Equals(reference, p.TransactionReference, StringComparison.OrdinalIgnoreCase), "Use the outgoing refund reference, not the original incoming payment reference.");
            Require(!await db.Refunds.AnyAsync(x => x.PayoutReference == reference), "Refund transfer reference already used.");
        }
        else reference = null;
        var completed = await db.Refunds.Where(x => x.PaymentId == p.PaymentId && x.Status == "Completed").SumAsync(x => x.Amount);
        Require(r.Amount > 0 && completed + r.Amount <= p.Amount, "Refund limit exceeded. Reconcile before retrying.");
        r.Status = "Completed"; r.RefundedAt = DateTime.Now; r.ProcessedByUserId = staffId; r.PayoutReference = reference;
        p.Status = completed + r.Amount == p.Amount ? "Refunded" : "PartiallyRefunded";
        // Keep Orders.Status = Completed; never undo preparation/consumption automatically.
        await db.SaveChangesAsync();

        // Reverse stamps when payment is fully refunded

        if (p.Status == "Refunded")
        {
            await LoyaltyService.ReverseFullRefundAsync(
                db,
                p.PaymentId,
                r.RefundId);
        }

        await tx.CommitAsync();
    }

    // Admin-only via controller. One return per refund/source; never return prepared drinks.
    public async Task RestockAsync(int refundId, int sourceId, decimal quantity, bool verified, string? note, int adminId)
    {
        note = note?.Trim();
        Require(verified && !string.IsNullOrWhiteSpace(note) && note.Length <= 350, "Physical stock inspection and note required.");
        Require(quantity > 0 && quantity <= 999999999999999.999m && decimal.Round(quantity,3) == quantity, "Invalid base-unit quantity.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var refund = await RefundAsync(refundId);
        Require(refund.Status == "Completed", "Complete the refund first.");
        var p = await PaymentAsync(refund.PaymentId);
        var src = await db.InventoryTransactions.Include(x => x.RawItem).SingleOrDefaultAsync(x => x.InventoryTransactionId == sourceId);
        Require(src != null && src.TransactionType == "OrderConsumption" && src.OrderId == p.OrderId && src.QuantityChange < 0 && src.SupplierDeliveryItemId.HasValue && src.OrderItemId.HasValue, "Invalid original consumption record.");
        // Conservative allowlist for this demo: only unopened, unused, controlled-storage dry ingredients.
        Require(src!.RawItem.IsActive && (src.RawItem.Name == "Coffee Beans" || src.RawItem.Name == "Sugar"), "This raw item is not eligible for refund restocking.");
        Require(!await db.InventoryTransactions.AnyAsync(x => x.RefundId == refundId && x.SourceConsumptionId == sourceId), "A stock return already exists for this refund and source.");
        // Include all historical restocks for this order line and batch, even legacy rows without source ID.
        var already = await db.InventoryTransactions.Where(x => x.TransactionType == "RefundRestock" && x.OrderId == p.OrderId && x.OrderItemId == src.OrderItemId && x.RawItemId == src.RawItemId && x.SupplierDeliveryItemId == src.SupplierDeliveryItemId).SumAsync(x => x.QuantityChange);
        Require(already >= 0 && quantity <= -src.QuantityChange - already, "Return exceeds original consumed quantity.");
        var batch = await db.SupplierDeliveryItems.SingleAsync(x => x.SupplierDeliveryItemId == src.SupplierDeliveryItemId!.Value);
        var inventory = await db.Inventories.SingleAsync(x => x.RawItemId == src.RawItemId);
        var now = DateTime.Now;
        Require(batch.RawItemId == src.RawItemId && (!batch.ExpiryDate.HasValue || batch.ExpiryDate.Value > DateOnly.FromDateTime(now)), "Batch expired or does not match.");
        var supplierTotal = await db.SupplierDeliveryItems.Where(x => x.RawItemId == src.RawItemId)
            .SumAsync(x => (decimal?)x.QuantityRemaining) ?? 0m;
        var productionTotal = await db.FinishedProductBatches.Where(x => x.RawItemId == src.RawItemId)
            .SumAsync(x => (decimal?)x.QuantityRemaining) ?? 0m;
        var batchTotal = supplierTotal + productionTotal;
        Require(!src.FinishedProductBatchId.HasValue && src.UnitCost is >= 0 &&
            src.RawItemId == batch.RawItemId && !src.RawItem.IsFinishedProduct,
            "Only verified unused dry ingredients from the original supplier batch may be returned.");
        Require(!string.Equals(src.RawItem.BaseUnit, "pcs", StringComparison.OrdinalIgnoreCase)
            || quantity % 1m == 0m, "Pieces must be whole.");
        Require(!await db.SupplierDeliveryItems.AnyAsync(b => b.RawItemId == src.RawItemId &&
            (b.QuantityRemaining < 0 || b.QuantityRemaining > b.QuantityReceived)) &&
            !await db.FinishedProductBatches.AnyAsync(b => b.RawItemId == src.RawItemId && b.QuantityRemaining != 0),
            "Check stock balances before returning an ingredient.");
        Require(p.Order.Status == "Completed" && (p.Status == "Refunded" || p.Status == "PartiallyRefunded"),
            "Check the payment and completed refund before restocking.");
        Require(inventory.QuantityOnHand == batchTotal && inventory.QuantityOnHand >= 0 && batch.QuantityRemaining >= 0 && batch.QuantityRemaining + quantity <= batch.QuantityReceived, "Inventory mismatch or batch capacity exceeded.");
        var before = inventory.QuantityOnHand; var batchBefore = batch.QuantityRemaining;
        inventory.QuantityOnHand += quantity; inventory.UpdatedAt = now; batch.QuantityRemaining += quantity;
        db.InventoryTransactions.Add(new InventoryTransaction { RawItemId = src.RawItemId, SupplierDeliveryItemId = batch.SupplierDeliveryItemId,
            OrderId = p.OrderId, OrderItemId = src.OrderItemId, RefundId = refundId, UserId = adminId, SourceConsumptionId = sourceId,
            TransactionType = "RefundRestock", QuantityChange = quantity, TotalQuantityBefore = before, TotalQuantityAfter = inventory.QuantityOnHand,
            BatchQuantityBefore = batchBefore, BatchQuantityAfter = batch.QuantityRemaining, UnitCost = src.UnitCost,
            Notes = $"Verified unused stock return: {note}", CreatedAt = now });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
