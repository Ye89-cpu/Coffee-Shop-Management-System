using System.Data;
using CoffeeShopTestDb.Services;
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

    private async Task CheckLedgerAsync(Payment p)
    {
        var paidBack = await db.Refunds.Where(r=>r.PaymentId==p.PaymentId && r.Status=="Completed").SumAsync(r=>r.Amount);
        Require((p.Status=="Paid" && paidBack==0) ||
                (p.Status=="PartiallyRefunded" && paidBack>0 && paidBack<p.Amount),
                "Payment status and refund total disagree. Reconcile before continuing.");
    }

    private async Task<Refund> RefundAsync(int paymentId, int id) =>
        await db.Refunds.SingleOrDefaultAsync(r => r.RefundId == id && r.PaymentId == paymentId)
        ?? throw new InvalidOperationException("Refund not found.");

    private async Task<decimal> ResolveRequestedAmountAsync(Payment payment, string? scope, int? orderItemId)
    {
        if (scope == "FullOrder")
        {
            Require(!orderItemId.HasValue, "A full-order refund must not select a menu item.");
            return payment.Amount;
        }

        Require(scope == "MenuItem" && orderItemId.HasValue,
            "Choose either a full-order refund or one menu item.");

        var item = await db.OrderItems.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrderItemId == orderItemId.Value &&
                                      x.OrderId == payment.OrderId);
        Require(item != null, "The selected menu item does not belong to this order.");

        var amount = item!.Subtotal ?? (item.Quantity * item.UnitPrice);
        Require(amount > 0 && decimal.Round(amount, 2) == amount,
            "The selected menu item has no refundable value.");
        return amount;
    }

    private async Task ValidateRefundTargetAsync(Payment payment, Refund refund)
    {
        if (refund.RefundScope == "FullOrder")
        {
            Require(!refund.OrderItemId.HasValue && refund.Amount == payment.Amount,
                "Full-order refund amount does not match the original payment.");
            return;
        }

        if (refund.RefundScope == "MenuItem" && refund.OrderItemId.HasValue)
        {
            var item = await db.OrderItems.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrderItemId == refund.OrderItemId.Value &&
                                          x.OrderId == payment.OrderId);
            Require(item != null, "Refund menu item does not belong to the original order.");
            var exactAmount = item!.Subtotal ?? (item.Quantity * item.UnitPrice);
            Require(refund.Amount == exactAmount,
                "Refund amount does not match the original menu-item line total.");
            return;
        }

        Require(false, "This is a legacy refund record. Reconcile it manually before approval.");
    }

    private async Task EnsureNoConflictingTargetAsync(Payment payment, int? exceptRefundId = null)
    {
        var active = db.Refunds.Where(x => x.PaymentId == payment.PaymentId &&
            (x.Status == "Pending" || x.Status == "Approved" || x.Status == "Completed"));
        if (exceptRefundId.HasValue)
            active = active.Where(x => x.RefundId != exceptRefundId.Value);

        // One refund decision per order: either the entire order or one complete menu-item line.
        // This prevents combining several item refunds into an unreviewed partial-order refund.
        Require(!await active.AnyAsync(),
            "This order already has a pending, approved or completed refund. Only one refund request is allowed per order.");
    }

    public async Task RequestAsync(int paymentId, string? scope, int? orderItemId,
        string? reason, Guid requestId, int staffId)
    {
        reason = reason?.Trim();
        Require(!string.IsNullOrWhiteSpace(reason) && reason.Length <= 500 && requestId != Guid.Empty,
            "Enter a valid refund reason (maximum 500 characters).");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // The requester must be an active cashier with Refund Request permission.
        var allowed = await db.Database.SqlQuery<int>($@"
            SELECT u.UserId AS [Value]
            FROM dbo.Users u
            INNER JOIN dbo.Roles roleRow ON roleRow.RoleId=u.RoleId
            INNER JOIN dbo.CashierAccess a ON a.UserId=u.UserId
            WHERE u.UserId={staffId} AND u.IsActive=1 AND roleRow.IsActive=1
              AND roleRow.RoleName=N'Cashier'
              AND (a.RightsMask & {CounterAccess.Request})<>0").AnyAsync();
        Require(allowed, "Only a cashier with Refund Request permission can submit a refund.");

        var payment = await PaymentAsync(paymentId);
        var amount = await ResolveRequestedAmountAsync(payment, scope, orderItemId);

        var prior = await db.Refunds.SingleOrDefaultAsync(r => r.ClientRequestId == requestId);
        if (prior != null)
        {
            Require(prior.PaymentId == paymentId &&
                    prior.RequestedByUserId == staffId &&
                    prior.Amount == amount &&
                    prior.RefundScope == scope &&
                    prior.OrderItemId == orderItemId &&
                    prior.Reason == reason,
                "Request ID already used for a different refund request.");
            await tx.CommitAsync();
            return;
        }

        // Refunds may only be requested on the same local business day the order was placed.
        Require(payment.Order.OrderedAt.Date == DateTime.Today,
            "Refund requests are allowed only on the day the order was placed.");

        Eligible(payment);
        await CheckLedgerAsync(payment);
        await EnsureNoConflictingTargetAsync(payment);

        var held = await db.Refunds.Where(r => r.PaymentId == paymentId &&
            (r.Status == "Pending" || r.Status == "Approved" || r.Status == "Completed"))
            .SumAsync(r => r.Amount);
        Require(amount <= payment.Amount - held,
            "The selected order item exceeds the remaining refundable balance.");

        var requestedAt = DateTime.Now;
        Require(RefundWindow.Open(payment, requestedAt),
            $"Request a refund within {RefundWindow.Minutes} minutes of payment and before midnight on the order date.");
        db.Refunds.Add(new Refund
        {
            PaymentId = paymentId,
            Amount = amount,
            RefundScope = scope!,
            OrderItemId = orderItemId,
            Reason = reason!,
            Status = "Pending",
            RequestedAt = requestedAt,
            RequestedByUserId = staffId,
            ProcessedByUserId = staffId,
            ClientRequestId = requestId
        });

        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task ReviewAsync(int paymentId, int refundId, bool approve, string? note, int adminId)
    {
        note = note?.Trim();
        Require((note?.Length ?? 0) <= 500 && (approve || !string.IsNullOrWhiteSpace(note)), "Rejection requires a reason (max 500 characters).");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await RefundAsync(paymentId, refundId);
        Require(r.Status == "Pending", "Only pending refunds can be reviewed.");
        Require(r.RequestedByUserId.HasValue && r.RequestedByUserId != adminId, "A different Admin must review this request; legacy requests require reconciliation.");
        var p = await PaymentAsync(r.PaymentId);
        if (approve)
        {
            Require(RefundWindow.Open(p, r.RequestedAt),
                "This request was submitted outside the allowed refund window. Reject it with a reason.");
            Eligible(p);
            await CheckLedgerAsync(p);
            await ValidateRefundTargetAsync(p, r);
            await EnsureNoConflictingTargetAsync(p, r.RefundId);
            var total = await db.Refunds.Where(x => x.PaymentId == p.PaymentId &&
                (x.Status == "Pending" || x.Status == "Approved" || x.Status == "Completed")).SumAsync(x => x.Amount);
            Require(total <= p.Amount, "Refund limit exceeded.");
        }
        r.Status = approve ? "Approved" : "Rejected";
        r.ReviewedByUserId = adminId; r.ReviewedAt = DateTime.Now; r.ReviewNote = note;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    // Claim before returning any money. No automatic claim reset: reconcile uncertain payouts manually.
    public async Task ClaimAsync(int paymentId, int refundId, int staffId)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // A simultaneous permissions edit must not leave a payout assigned to a cashier who lost access.
        var allowed = await db.Database.SqlQuery<int>($@"
            SELECT u.UserId AS [Value] FROM dbo.Users u JOIN dbo.Roles roleRow ON roleRow.RoleId=u.RoleId
            LEFT JOIN dbo.CashierAccess a ON a.UserId=u.UserId
            WHERE u.UserId={staffId} AND u.IsActive=1 AND roleRow.IsActive=1
              AND (roleRow.RoleName=N'Admin' OR
                   (roleRow.RoleName=N'Cashier' AND (a.RightsMask & {CounterAccess.Payout})<>0))").AnyAsync();
        Require(allowed, "Payout access changed. Refresh before continuing.");
        var r = await RefundAsync(paymentId, refundId);
        Require(r.Status == "Approved" && r.ReviewedByUserId.HasValue && r.RequestedByUserId.HasValue && r.ReviewedByUserId != r.RequestedByUserId, "Refund is not approved.");
        var payment = await PaymentAsync(r.PaymentId);
        Require(RefundWindow.Open(payment, r.RequestedAt), "Refund request is outside the allowed window. Reconcile before payout.");
        Eligible(payment);
        await CheckLedgerAsync(payment);
        await ValidateRefundTargetAsync(payment, r);
        var reserved = await db.Refunds.Where(x => x.PaymentId == paymentId &&
            (x.Status == "Approved" || x.Status == "Pending" || x.Status == "Completed")).SumAsync(x => x.Amount);
        Require(r.Amount > 0 && reserved <= payment.Amount, "Reconcile refund totals before paying out.");
        Require(!r.PayoutStartedByUserId.HasValue, "Payout already claimed. Do not return money again.");
        r.PayoutStartedByUserId = staffId; r.PayoutStartedAt = DateTime.Now;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public async Task CompleteAsync(int paymentId, int refundId, string? reference, bool verified, int staffId)
    {
        reference = reference?.Trim();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await RefundAsync(paymentId, refundId);
        if (r.Status == "Completed") { await tx.CommitAsync(); return; }
        Require(r.Status == "Approved" && r.ReviewedByUserId.HasValue && r.RequestedByUserId.HasValue && r.RequestedByUserId != r.ReviewedByUserId && r.PayoutStartedByUserId == staffId, "Claimed approved refund required.");
        Require(verified, "Confirm money has actually been returned.");
        var p = await PaymentAsync(r.PaymentId);
        Require(RefundWindow.Open(p, r.RequestedAt), "Refund request is outside the allowed window. Reconcile before payout.");
        Eligible(p);
        await CheckLedgerAsync(p);
        await ValidateRefundTargetAsync(p, r);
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

        if (p.Status == "Refunded")
        {
            await LoyaltyService.ReverseFullRefundAsync(db, p.PaymentId, r.RefundId);
        }
        else if (r.RefundScope == "MenuItem" && r.OrderItemId.HasValue)
        {
            await LoyaltyService.ReverseItemRefundAsync(db, p.PaymentId, r.RefundId, r.OrderItemId.Value);
        }

        await tx.CommitAsync();
    }

    // Admin-only via controller. One return per refund/source; never return prepared drinks.
    public async Task RestockAsync(int paymentId, int refundId, int sourceId, decimal quantity, bool verified, string? note, int adminId)
    {
        note = note?.Trim();
        Require(verified && !string.IsNullOrWhiteSpace(note) && note.Length <= 350, "Physical stock inspection and note required.");
        Require(quantity > 0 && quantity <= 999999999999999.999m && decimal.Round(quantity,3) == quantity, "Invalid base-unit quantity.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var refund = await RefundAsync(paymentId, refundId);
        Require(refund.Status == "Completed", "Complete the refund first.");
        Require(refund.RefundScope == "FullOrder" || refund.RefundScope == "MenuItem",
            "Legacy stock returns require manual reconciliation.");
        var p = await PaymentAsync(refund.PaymentId);
        var src = await db.InventoryTransactions.Include(x => x.RawItem).SingleOrDefaultAsync(x => x.InventoryTransactionId == sourceId);
        Require(src != null && src.TransactionType == "OrderConsumption" && src.OrderId == p.OrderId && src.QuantityChange < 0 && src.SupplierDeliveryItemId.HasValue && src.OrderItemId.HasValue, "Invalid original consumption record.");
        Require(refund.RefundScope == "FullOrder" || refund.OrderItemId == src!.OrderItemId,
            "You can only restock the refunded order line.");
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
