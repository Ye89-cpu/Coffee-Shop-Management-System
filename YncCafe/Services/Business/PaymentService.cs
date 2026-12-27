
using System.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public class PaymentService
    {
        private readonly CoffeeShopBusinessDbContext
            _context;

        public PaymentService(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        public async Task<int> CompletePaymentAsync(
            PaymentFormViewModel model,
            int userId)
        {
            // =====================================
            // 1. VALIDATE STAFF AND REQUEST
            // =====================================

            if (userId <= 0 || model.OrderId <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid payment request.");
            }

            if (model.Method != "Cash" &&
                model.Method != "MobileBanking")
            {
                throw new InvalidOperationException(
                    "Invalid payment method.");
            }

            // =====================================
            // 2. BEGIN DATABASE TRANSACTION
            // =====================================

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // =====================================
            // 3. LOAD ORDER FROM DATABASE
            // =====================================

            var order = await _context.Orders
                .FirstOrDefaultAsync(o =>
                    o.OrderId == model.OrderId);

            if (order == null)
            {
                throw new InvalidOperationException(
                    "Order not found.");
            }

            // =====================================
            // 4. PREVENT DUPLICATE PAYMENT
            // =====================================

            var existingPayment = await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.OrderId == order.OrderId);

            if (existingPayment != null)
            {
                if (existingPayment.Status == "Paid" &&
                    order.Status == "Completed")
                {
                    await transaction.CommitAsync();

                    return existingPayment.PaymentId;
                }

                throw new InvalidOperationException(
                    "A payment record already exists. " +
                    "Please review payment history.");
            }

            if (order.Status != "Confirmed")
            {
                throw new InvalidOperationException(
                    "Only confirmed orders can be paid.");
            }

            decimal totalAmount = order.TotalAmount;

            if (totalAmount <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid order total.");
            }

            // =====================================
            // 5. VERIFY ORDER ITEMS
            // =====================================

            var orderItems = await _context.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == order.OrderId)
                .ToListAsync();

            if (orderItems.Count == 0 ||
                orderItems.Sum(i =>
                    i.Quantity * i.UnitPrice) != totalAmount)
            {
                throw new InvalidOperationException(
                    "Order total verification failed.");
            }

            decimal? cashReceived = null;
            decimal? changeAmount = null;

            string? provider = null;
            string? reference = null;

            // =====================================
            // 6. CASH PAYMENT
            // =====================================

            if (model.Method == "Cash")
            {
                if (!model.CashReceived.HasValue)
                {
                    throw new InvalidOperationException(
                        "Enter cash received.");
                }

                decimal received =
                    model.CashReceived.Value;

                if (received < totalAmount)
                {
                    throw new InvalidOperationException(
                        "Insufficient cash received.");
                }

                if (received > 9999999999999999.99m ||
                    decimal.Round(received, 2) != received)
                {
                    throw new InvalidOperationException(
                        "Invalid cash amount.");
                }

                cashReceived = received;

                changeAmount =
                    received - totalAmount;
            }

            // =====================================
            // 7. MOBILE BANKING PAYMENT
            // =====================================

            else
            {
                provider =
                    model.BankingProvider?.Trim();

                reference =
                    model.TransactionReference?.Trim();

                if (provider != "KBZPay" &&
                    provider != "WavePay" &&
                    provider != "Other")
                {
                    throw new InvalidOperationException(
                        "Select a banking provider.");
                }

                if (string.IsNullOrWhiteSpace(reference) ||
                    reference.Length > 100)
                {
                    throw new InvalidOperationException(
                        "Enter a valid transaction reference.");
                }

                if (!model.PaymentVerified)
                {
                    throw new InvalidOperationException(
                        "Verify the transferred payment first.");
                }

                if (model.TransferredAmount != totalAmount)
                {
                    throw new InvalidOperationException(
                        "Transferred amount must match " +
                        "the order total.");
                }

                bool referenceExists =
                    await _context.Payments.AnyAsync(p =>
                        p.BankingProvider == provider &&
                        p.TransactionReference == reference);

                if (referenceExists)
                {
                    throw new InvalidOperationException(
                        "This transaction reference " +
                        "has already been used.");
                }
            }

            // =====================================
            // 8. CREATE PAYMENT RECORD
            // =====================================

            var payment = new Payment
            {
                OrderId = order.OrderId,

                Amount = totalAmount,

                Method = model.Method,

                Status = "Paid",

                PaidAt = DateTime.Now,

                CashReceived = cashReceived,

                ChangeAmount = changeAmount,

                BankingProvider = provider,

                TransactionReference = reference,

                ReceivedByUserId = userId
            };

            _context.Payments.Add(payment);

            // =====================================
            // 9. COMPLETE ORDER
            // =====================================

            order.Status = "Completed";

            // =====================================
            // 10. SAVE ATOMICALLY
            // =====================================

            // Save Payment and Complete Order

            await _context.SaveChangesAsync();

            // Automatically earn customer loyalty stamps

            await LoyaltyService.EarnAsync(
                _context,
                order.OrderId,
                payment.PaymentId);

            // Commit payment and stamps together

            await transaction.CommitAsync();

            return payment.PaymentId;
        }
    }
}
