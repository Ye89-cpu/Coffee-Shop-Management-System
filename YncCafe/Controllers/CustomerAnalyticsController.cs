using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Globalization;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerAnalyticsController : Controller
    {
        private readonly CoffeeShopDbContext _auth;

        private readonly CoffeeShopBusinessDbContext _db;

        public CustomerAnalyticsController(
            CoffeeShopDbContext auth,
            CoffeeShopBusinessDbContext db)
        {
            _auth = auth;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // =====================================
            // 1. ADMIN SECURITY
            // =====================================

            var adminValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(adminValue, out int adminId))
            {
                return Forbid();
            }

            var validAdmin = await _auth.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.UserId == adminId &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Admin");

            if (!validAdmin)
            {
                return Forbid();
            }

            var model = new CustomerAnalyticsViewModel();

            var now = DateTime.Now;

            var currentMonth = new DateTime(
                now.Year,
                now.Month,
                1);

            var nextMonth = currentMonth.AddMonths(1);

            var chartStart = currentMonth.AddMonths(-5);

            // =====================================
            // 2. CUSTOMER STATISTICS
            // =====================================

            var customers = _auth.Users
                .AsNoTracking()
                .Where(u =>
                    u.Role.RoleName == "Customer");

            model.TotalCustomers =
                await customers.CountAsync();

            model.ActiveCustomers =
                await customers.CountAsync(u =>
                    u.IsActive);

            model.InactiveCustomers =
                model.TotalCustomers -
                model.ActiveCustomers;

            model.NewCustomers =
                await customers.CountAsync(u =>
                    u.CreatedAt >= currentMonth &&
                    u.CreatedAt < nextMonth);

            // =====================================
            // 3. COMPLETED CUSTOMER ORDERS
            // =====================================

            var orders = _db.Orders
                .AsNoTracking()
                .Where(o =>
                    o.CustomerUserId != null &&
                    o.Status == "Completed");

            model.CompletedOrders =
                await orders.CountAsync();

            model.TotalOrderValue =
                await orders.SumAsync(o =>
                    (decimal?)o.TotalAmount) ?? 0;

            model.AverageOrderValue =
                model.CompletedOrders == 0
                    ? 0
                    : model.TotalOrderValue /
                        model.CompletedOrders;

            model.PurchasingCustomers =
                await orders
                    .Select(o => o.CustomerUserId)
                    .Distinct()
                    .CountAsync();

            model.RepeatCustomers =
                await orders
                    .GroupBy(o => o.CustomerUserId)
                    .Where(g => g.Count() >= 2)
                    .CountAsync();

            // =====================================
            // 4. MONTHLY CUSTOMER GROWTH
            // =====================================

            var registrationData = await customers
                .Where(u =>
                    u.CreatedAt >= chartStart &&
                    u.CreatedAt < nextMonth)
                .GroupBy(u => new
                {
                    u.CreatedAt.Year,
                    u.CreatedAt.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Count = g.Count()
                })
                .ToListAsync();

            var monthlyOrders = await orders
                .Where(o =>
                    o.OrderedAt >= chartStart &&
                    o.OrderedAt < nextMonth)
                .GroupBy(o => new
                {
                    o.OrderedAt.Year,
                    o.OrderedAt.Month
                })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Count = g.Count(),
                    Amount = g.Sum(o => o.TotalAmount)
                })
                .ToListAsync();

            for (int i = 0; i < 6; i++)
            {
                var month = chartStart.AddMonths(i);

                var registrations = registrationData
                    .FirstOrDefault(x =>
                        x.Year == month.Year &&
                        x.Month == month.Month);

                var sales = monthlyOrders
                    .FirstOrDefault(x =>
                        x.Year == month.Year &&
                        x.Month == month.Month);

                model.MonthlyData.Add(
                    new CustomerMonthlyAnalytics
                    {
                        Month = month.ToString(
                            "MMM yyyy",
                            CultureInfo.InvariantCulture),

                        NewCustomers =
                            registrations?.Count ?? 0,

                        CompletedOrders =
                            sales?.Count ?? 0,

                        OrderValue =
                            sales?.Amount ?? 0
                    });
            }

            // =====================================
            // 5. MOST FAVOURITE MENU ITEMS
            // =====================================

            model.TotalFavourites =
                await _db.CustomerFavourites
                    .CountAsync();

            model.FavouriteMenus = await (
                from favourite in _db.CustomerFavourites
                    .AsNoTracking()

                join menu in _db.Menus
                    .AsNoTracking()

                on favourite.MenuId equals menu.MenuId

                group favourite by new
                {
                    menu.MenuId,
                    menu.Name
                }
                into g

                orderby g.Count() descending,
                    g.Key.Name

                select new CustomerAnalyticsChartItem
                {
                    Label = g.Key.Name,
                    Value = g.Count()
                }
            )
            .Take(10)
            .ToListAsync();

            // =====================================
            // 6. CUSTOMER REVIEWS
            // =====================================

            var reviews = _db.CustomerReviews
                .AsNoTracking();

            model.TotalReviews =
                await reviews.CountAsync();

            model.ApprovedReviews =
                await reviews.CountAsync(r =>
                    r.Status == "Approved");

            model.PendingReviews =
                await reviews.CountAsync(r =>
                    r.Status == "Pending");

            model.AverageRating =
                await reviews
                    .Where(r => r.Status == "Approved")
                    .AverageAsync(r =>
                        (decimal?)r.Rating) ?? 0;

            var ratingData = await reviews
                .Where(r => r.Status == "Approved")
                .GroupBy(r => r.Rating)
                .Select(g => new
                {
                    Rating = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            for (int i = 5; i >= 1; i--)
            {
                var rating = ratingData
                    .FirstOrDefault(x => x.Rating == i);

                model.Ratings.Add(
                    new CustomerAnalyticsChartItem
                    {
                        Label = $"{i} Star",
                        Value = rating?.Count ?? 0
                    });
            }

            // =====================================
            // 7. GENDER DISTRIBUTION
            // =====================================

            model.Genders = await (
                from user in customers

                join profile in _auth.CustomerProfiles
                    .AsNoTracking()

                on user.UserId equals profile.UserId
                into profiles

                from profile in profiles.DefaultIfEmpty()

                group user by
                    (profile == null ||
                     profile.Gender == ""
                        ? "Unknown"
                        : profile.Gender)
                into g

                orderby g.Count() descending

                select new CustomerAnalyticsChartItem
                {
                    Label = g.Key,
                    Value = g.Count()
                }
            ).ToListAsync();

            // =====================================
            // 8. COFFEE CLUB ANALYTICS
            // =====================================

            var loyalty = await _db.Database
                .SqlQueryRaw<CustomerAnalyticsLoyaltyRow>(
                    """
                    SELECT
                        TransactionType,

                        SUM(CupChange) AS TotalCupChange

                    FROM dbo.CustomerLoyaltyTransaction

                    WHERE TransactionType IN
                        ('Earn', 'Redeem')

                    GROUP BY TransactionType
                    """)
                .ToListAsync();

            model.EarnedStamps = loyalty
                .Where(x => x.TransactionType == "Earn")
                .Sum(x => x.TotalCupChange);

            var redeemedStamps = loyalty
                .Where(x => x.TransactionType == "Redeem")
                .Sum(x => x.TotalCupChange);

            model.RedeemedRewards =
                Math.Abs(redeemedStamps) / 20;

            // =====================================
            // 9. TOP SPENDING CUSTOMERS
            // =====================================

            model.TopCustomers = await _db.Database
                .SqlQueryRaw<CustomerAnalyticsTopCustomer>(
                    """
                    SELECT TOP (10)

                        u.UserId,

                        u.FullName,

                        COUNT(o.OrderId) AS CompletedOrders,

                        SUM(o.TotalAmount) AS TotalSpent,

                        MAX(o.OrderedAt) AS LastPurchase

                    FROM dbo.Users u

                    INNER JOIN dbo.Roles r
                        ON r.RoleId = u.RoleId

                    INNER JOIN dbo.Orders o
                        ON o.CustomerUserId = u.UserId

                    WHERE r.RoleName = 'Customer'
                      AND o.Status = 'Completed'

                    GROUP BY
                        u.UserId,
                        u.FullName

                    HAVING SUM(o.TotalAmount) > 0

                    ORDER BY
                        TotalSpent DESC,
                        u.UserId
                    """)
                .ToListAsync();

            model.GeneratedAt = DateTime.Now;

            return View(model);
        }
    }
}