using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Customer;

using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services.Business
{
    public static class LoyaltyService
    {
        private static readonly string[] DrinkCategories =
        {
            "Hot Coffee",
            "Iced Coffee",
            "Tea & Matcha",
            "Milk & Cocoa",
            "Juices & Soda",
            "Blended Drinks",
            "Bottled & Canned"
        };

        // ======================================
        // EARN CUSTOMER STAMPS
        // ======================================

        public static async Task EarnAsync(
            CoffeeShopBusinessDbContext db,
            int orderId,
            int paymentId)
        {
            var payment = await db.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == paymentId &&
                    p.OrderId == orderId &&
                    p.Status == "Paid");

            if (payment == null ||
                payment.Amount <= 0)
            {
                return;
            }

            var order = await db.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.OrderId == orderId &&
                    o.Status == "Completed");

            if (order?.CustomerUserId == null)
            {
                return;
            }

            // Prevent duplicate stamps

            bool alreadyEarned =
                await db.CustomerLoyaltyTransactions
                    .AnyAsync(t =>
                        t.PaymentId == paymentId &&
                        t.TransactionType == "Earn");

            if (alreadyEarned)
            {
                return;
            }

            // Count eligible drinks

            int cups = await
                (
                    from item in db.OrderItems

                    join menu in db.Menus
                        on item.MenuId equals menu.MenuId

                    join category in db.MenuCategories
                        on menu.MenuCategoryId
                        equals (int?)category.MenuCategoryId

                    where item.OrderId == orderId
                        && item.UnitPrice > 0
                        && DrinkCategories.Contains(
                            category.Name)

                    select item.Quantity
                )
                .SumAsync();

            if (cups <= 0)
            {
                return;
            }

            var transaction =
                new CustomerLoyaltyTransaction
                {
                    UserId = order.CustomerUserId.Value,

                    OrderId = orderId,

                    PaymentId = paymentId,

                    TransactionType = "Earn",

                    CupChange = cups,

                    Notes =
                        $"Earned {cups} stamps from Order #{orderId}",

                    CreatedAt = DateTime.Now
                };

            db.CustomerLoyaltyTransactions
                .Add(transaction);

            await db.SaveChangesAsync();
        }

        // ======================================
        // REMOVE STAMPS AFTER FULL REFUND
        // ======================================

        public static async Task ReverseFullRefundAsync(
            CoffeeShopBusinessDbContext db,
            int paymentId,
            int refundId)
        {
            var payment = await db.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == paymentId &&
                    p.Status == "Refunded");

            if (payment == null)
            {
                return;
            }

            bool alreadyReversed =
                await db.CustomerLoyaltyTransactions
                    .AnyAsync(t =>
                        t.PaymentId == paymentId &&
                        t.TransactionType == "Refund");

            if (alreadyReversed)
            {
                return;
            }

            var earned =
                await db.CustomerLoyaltyTransactions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t =>
                        t.PaymentId == paymentId &&
                        t.TransactionType == "Earn");

            if (earned == null)
            {
                return;
            }

            db.CustomerLoyaltyTransactions.Add(
                new CustomerLoyaltyTransaction
                {
                    UserId = earned.UserId,

                    OrderId = earned.OrderId,

                    PaymentId = paymentId,

                    RefundId = refundId,

                    TransactionType = "Refund",

                    CupChange = -earned.CupChange,

                    Notes =
                        $"Full refund for Order #{earned.OrderId}",

                    CreatedAt = DateTime.Now
                });

            await db.SaveChangesAsync();
        }

        // Reverse stamps for a paid drink line refunded on its own. One active refund per payment.
        public static async Task ReverseItemRefundAsync(CoffeeShopBusinessDbContext db,
            int paymentId, int refundId, int orderItemId)
        {
            if (await db.CustomerLoyaltyTransactions.AnyAsync(t =>
                t.PaymentId == paymentId && t.TransactionType == "Refund")) return;

            var earned = await db.CustomerLoyaltyTransactions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.PaymentId == paymentId && t.TransactionType == "Earn");
            if (earned == null || earned.CupChange <= 0) return;

            var cups = await (from item in db.OrderItems
                join menu in db.Menus on item.MenuId equals menu.MenuId
                join category in db.MenuCategories on menu.MenuCategoryId equals (int?)category.MenuCategoryId
                where item.OrderItemId == orderItemId && item.OrderId == earned.OrderId
                    && item.UnitPrice > 0 && DrinkCategories.Contains(category.Name)
                select item.Quantity).SingleOrDefaultAsync();
            cups = Math.Min(cups, earned.CupChange);
            if (cups <= 0) return;
            db.CustomerLoyaltyTransactions.Add(new CustomerLoyaltyTransaction
            {
                UserId = earned.UserId, OrderId = earned.OrderId, PaymentId = paymentId,
                RefundId = refundId, TransactionType = "Refund", CupChange = -cups,
                Notes = $"Menu item refund for Order #{earned.OrderId}", CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
        }

        // ======================================
        // VALIDATE REWARD REDEMPTION
        // ======================================

        public static async Task ValidateRewardAsync(
            CoffeeShopBusinessDbContext context,
            int userId)
        {
            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Reward validation requires a transaction.");
            }

            var activeUserId = await context.Database
                .SqlQuery<int>($"""
                    SELECT UserId AS [Value]
                    FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
                    WHERE UserId = {userId}
                      AND IsActive = 1
                    """)
                .SingleOrDefaultAsync();

            if (activeUserId != userId || userId <= 0)
            {
                throw new OrderReservationException(
                    "Customer account is inactive.");
            }

            var balance = await context
                .CustomerLoyaltyTransactions
                .Where(x => x.UserId == userId)
                .SumAsync(x => (int?)x.CupChange) ?? 0;

            if (balance < 20)
            {
                throw new OrderReservationException(
                    "You need 20 stamps to redeem a free item.");
            }
        }

        // ======================================
        // REDEEM REWARD STAMPS
        // ======================================

        public static async Task RedeemAsync(
            CoffeeShopBusinessDbContext context,
            int userId,
            int orderId)
        {
            await ValidateRewardAsync(context, userId);

            var alreadyRedeemed = await context
                .CustomerLoyaltyTransactions
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == "Redeem");

            if (alreadyRedeemed)
            {
                throw new OrderReservationException(
                    "Reward has already been redeemed.");
            }

            context.CustomerLoyaltyTransactions.Add(
                new CustomerLoyaltyTransaction
                {
                    UserId = userId,
                    OrderId = orderId,
                    PaymentId = null,
                    RefundId = null,

                    TransactionType = "Redeem",
                    CupChange = -20,

                    Notes = $"Free menu item for Order #{orderId}",

                    CreatedAt = DateTime.Now
                });
        }

        // ======================================
        // RESTORE REWARD STAMPS
        // ======================================

        public static async Task RestoreRewardAsync(
            CoffeeShopBusinessDbContext context,
            int orderId)
        {
            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Reward restoration requires a transaction.");
            }

            var redemption = await context
                .CustomerLoyaltyTransactions
                .SingleOrDefaultAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == "Redeem");

            if (redemption == null)
                return;

            var alreadyRestored = await context
                .CustomerLoyaltyTransactions
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == "Restore");

            if (alreadyRestored)
                return;

            context.CustomerLoyaltyTransactions.Add(
                new CustomerLoyaltyTransaction
                {
                    UserId = redemption.UserId,
                    OrderId = orderId,

                    TransactionType = "Restore",
                    CupChange = 20,

                    Notes = $"Reward restored for cancelled Order #{orderId}",

                    CreatedAt = DateTime.Now
                });
        }
    }
}