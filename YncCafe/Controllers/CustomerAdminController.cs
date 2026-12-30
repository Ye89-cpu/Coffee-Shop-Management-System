using CoffeeShopTestDb.Services;
using Microsoft.AspNetCore.DataProtection;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerAdminController : Controller
    {
        private readonly CoffeeShopDbContext _auth;

        private readonly CoffeeShopBusinessDbContext _db;

        private const int PageSize = 10;

        private readonly IDataProtectionProvider _links;

        public CustomerAdminController(
            IDataProtectionProvider links,
            CoffeeShopDbContext auth,
            CoffeeShopBusinessDbContext db)
        {
            _links = links;
            _auth = auth;
            _db = db;
        }

        // ======================================
        // CUSTOMER DASHBOARD QUERY
        // ======================================

        private IQueryable<CustomerAdminRow> CustomerQuery()
        {
            return _auth.Database.SqlQueryRaw<CustomerAdminRow>(
                """
                SELECT
                    u.UserId,
                    u.FullName,
                    u.Email,
                    u.IsActive,
                    u.CreatedAt,
                    u.CustomerSessionVersion,

                    p.Age,
                    p.Gender,

                    CAST(
                        CASE
                            WHEN DATALENGTH(p.ProfilePhoto) > 0
                            THEN 1
                            ELSE 0
                        END
                    AS bit) AS HasPhoto,

                    COALESCE(o.CompletedOrders, 0)
                        AS CompletedOrders,

                    COALESCE(o.TotalSpent, 0)
                        AS TotalSpent,

                    o.LastOrderAt,

                    COALESCE(rv.ReviewCount, 0)
                        AS ReviewCount

                FROM dbo.Users AS u

                INNER JOIN dbo.Roles AS r
                    ON r.RoleId = u.RoleId

                LEFT JOIN dbo.CustomerProfile AS p
                    ON p.UserId = u.UserId

                LEFT JOIN
                (
                    SELECT
                        CustomerUserId,
                        COUNT(*) AS CompletedOrders,
                        SUM(TotalAmount) AS TotalSpent,
                        MAX(OrderedAt) AS LastOrderAt

                    FROM dbo.Orders

                    WHERE Status = 'Completed'
                      AND CustomerUserId IS NOT NULL

                    GROUP BY CustomerUserId
                ) AS o
                    ON o.CustomerUserId = u.UserId

                LEFT JOIN
                (
                    SELECT
                        CustomerUserId,
                        COUNT(*) AS ReviewCount

                    FROM dbo.CustomerReview

                    GROUP BY CustomerUserId
                ) AS rv
                    ON rv.CustomerUserId = u.UserId

                WHERE r.RoleName = 'Customer'
                """);
        }

        // ======================================
        // CHECK ACTIVE ADMIN
        // ======================================

        private async Task<bool> IsActiveAdminAsync()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(value, out int adminId))
            {
                return false;
            }

            return await _auth.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.UserId == adminId &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Admin");
        }

        // ======================================
        // 1. CUSTOMER MANAGEMENT
        // ======================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? gender,
            string sort = "newest",
            int page = 1)
        {
            if (!await IsActiveAdminAsync())
            {
                return Forbid();
            }

            var now = DateTime.Now;

            var firstDay = new DateTime(
                now.Year,
                now.Month,
                1);

            var nextMonth = firstDay.AddMonths(1);

            var customerUsers = _auth.Users
                .AsNoTracking()
                .Where(u =>
                    u.Role.RoleName == "Customer");

            var total = await customerUsers.CountAsync();

            var active = await customerUsers.CountAsync(
                u => u.IsActive);

            var newCustomers = await customerUsers
                .CountAsync(u =>
                    u.CreatedAt >= firstDay &&
                    u.CreatedAt < nextMonth);

            var query = CustomerQuery();

            search = search?.Trim();
            gender = gender?.Trim();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var memberSearch = search;

                if (memberSearch.StartsWith(
                    "YNC-",
                    StringComparison.OrdinalIgnoreCase))
                {
                    memberSearch = memberSearch[4..];
                }

                var isMemberId = int.TryParse(
                    memberSearch,
                    out int memberId);

                query = query.Where(x =>
                    x.FullName.Contains(search) ||
                    x.Email.Contains(search) ||
                    (isMemberId && x.UserId == memberId));
            }

            if (status == "Active")
            {
                query = query.Where(x => x.IsActive);
            }
            else if (status == "Inactive")
            {
                query = query.Where(x => !x.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(gender))
            {
                query = query.Where(x =>
                    x.Gender == gender);
            }

            query = sort switch
            {
                "oldest" => query.OrderBy(x => x.CreatedAt)
                    .ThenBy(x => x.UserId),

                "name" => query.OrderBy(x => x.FullName)
                    .ThenBy(x => x.UserId),

                "spending" => query
                    .OrderByDescending(x => x.TotalSpent)
                    .ThenBy(x => x.UserId),

                "orders" => query
                    .OrderByDescending(x => x.CompletedOrders)
                    .ThenBy(x => x.UserId),

                _ => query.OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.UserId)
            };

            var count = await query.CountAsync();

            var totalPages = Math.Max(
                1,
                (int)Math.Ceiling(count / (double)PageSize));

            page = Math.Clamp(page, 1, totalPages);

            var customers = await query
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var topCustomers = await CustomerQuery()
                .Where(x => x.TotalSpent > 0)
                .OrderByDescending(x => x.TotalSpent)
                .ThenBy(x => x.UserId)
                .Take(5)
                .ToListAsync();

            var genders = await _auth.CustomerProfiles
                .AsNoTracking()
                .Where(x =>
                    x.User.Role.RoleName == "Customer" &&
                    x.Gender != "")
                .Select(x => x.Gender)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();

            var model = new CustomerAdminIndexVM
            {
                TotalCustomers = total,
                ActiveCustomers = active,
                InactiveCustomers = total - active,
                NewCustomers = newCustomers,
                FilteredCount = count,
                Search = search,
                Gender = gender,
                Status = status,
                Sort = sort,
                CurrentPage = page,
                TotalPages = totalPages,
                Customers = customers,
                TopCustomers = topCustomers,
                Genders = genders
            };

            return View(model);
        }

        // ======================================
        // 2. CUSTOMER DETAILS
        // ======================================

        [HttpGet]
        public async Task<IActionResult> Details(
            string? key,
            string tab = "orders",
            int page = 1)
        {
            if (!CustomerLink.TryRead(_links, key, out var id))
                return NotFound();

            if (!await IsActiveAdminAsync())
            {
                return Forbid();
            }

            var customer = await CustomerQuery()
                .FirstOrDefaultAsync(x => x.UserId == id);

            if (customer == null)
            {
                return NotFound();
            }

            var balance = await _db.CustomerLoyaltyBalances
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.UserId == id);

            if (tab != "orders" &&
                tab != "rewards" &&
                tab != "reviews")
            {
                tab = "orders";
            }

            var model = new CustomerAdminDetailsVM
            {
                Customer = customer,
                TotalCupBalance = balance?.TotalCupBalance ?? 0,
                CurrentStamps = balance?.CurrentStamps ?? 0,
                AvailableRewards = balance?.AvailableRewards ?? 0,
                Tab = tab
            };

            void SetPage(int count)
            {
                model.TotalPages = Math.Max(
                    1,
                    (int)Math.Ceiling(count / (double)PageSize));

                model.CurrentPage = Math.Clamp(
                    page,
                    1,
                    model.TotalPages);
            }

            if (tab == "orders")
            {
                var orders = _db.Orders
                    .AsNoTracking()
                    .Where(o => o.CustomerUserId == id);

                SetPage(await orders.CountAsync());

                model.Orders = await orders
                    .OrderByDescending(o => o.OrderedAt)
                    .ThenByDescending(o => o.OrderId)
                    .Skip((model.CurrentPage - 1) * PageSize)
                    .Take(PageSize)
                    .Select(o => new CustomerAdminOrderVM
                    {
                        OrderId = o.OrderId,
                        OrderSource = o.OrderSource,
                        TotalAmount = o.TotalAmount,
                        Status = o.Status,
                        OrderedAt = o.OrderedAt
                    })
                    .ToListAsync();
            }
            else if (tab == "rewards")
            {
                var rewards = _db.Database
                    .SqlQuery<CustomerAdminRewardVM>(
                        $"""
                        SELECT
                            LoyaltyTransactionId,
                            OrderId,
                            TransactionType,
                            CupChange,
                            Notes,
                            CreatedAt
                        FROM dbo.CustomerLoyaltyTransaction
                        WHERE UserId = {id}
                        """);

                SetPage(await rewards.CountAsync());

                model.Rewards = await rewards
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.LoyaltyTransactionId)
                    .Skip((model.CurrentPage - 1) * PageSize)
                    .Take(PageSize)
                    .ToListAsync();
            }
            else
            {
                var reviews = _db.CustomerReviews
                    .AsNoTracking()
                    .Where(x => x.CustomerUserId == id);

                SetPage(await reviews.CountAsync());

                model.Reviews = await reviews
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.ReviewId)
                    .Skip((model.CurrentPage - 1) * PageSize)
                    .Take(PageSize)
                    .Select(x => new CustomerAdminReviewVM
                    {
                        ReviewId = x.ReviewId,
                        OrderId = x.OrderId,
                        Rating = x.Rating,
                        ReviewText = x.ReviewText,
                        Status = x.Status,
                        AdminReply = x.AdminReply,
                        CreatedAt = x.CreatedAt
                    })
                    .ToListAsync();
            }

            return View(model);
        }

        // ======================================
        // 3. CUSTOMER PHOTO
        // ======================================

        [HttpGet]
        public async Task<IActionResult> Photo(string? key)
        {
            if (!CustomerLink.TryRead(_links, key, out var id))
                return NotFound();

            if (!await IsActiveAdminAsync())
            {
                return Forbid();
            }

            var photo = await _auth.CustomerProfiles
                .AsNoTracking()
                .Where(p =>
                    p.UserId == id &&
                    p.User.Role.RoleName == "Customer")
                .Select(p => p.ProfilePhoto)
                .FirstOrDefaultAsync();

            if (photo == null || photo.Length == 0)
            {
                return NotFound();
            }

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            if (photo.Length >= 8 &&
                photo[0] == 0x89 &&
                photo[1] == 0x50 &&
                photo[2] == 0x4E &&
                photo[3] == 0x47)
            {
                return File(photo, "image/png");
            }

            if (photo.Length >= 3 &&
                photo[0] == 0xFF &&
                photo[1] == 0xD8 &&
                photo[2] == 0xFF)
            {
                return File(photo, "image/jpeg");
            }

            if (photo.Length >= 12 &&
                photo[0] == 0x52 &&
                photo[1] == 0x49 &&
                photo[2] == 0x46 &&
                photo[3] == 0x46 &&
                photo[8] == 0x57 &&
                photo[9] == 0x45 &&
                photo[10] == 0x42 &&
                photo[11] == 0x50)
            {
                return File(photo, "image/webp");
            }

            return NotFound();
        }

        // ======================================
        // 4. ACTIVATE / DEACTIVATE
        // ======================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            string? key,
            bool? active,
            int? version)
        {
            if (!CustomerLink.TryRead(_links, key, out var id))
                return NotFound();

            if (!await IsActiveAdminAsync())
            {
                return Forbid();
            }

            if (!ModelState.IsValid ||
                active == null ||
                version == null ||
                id <= 0)
            {
                return BadRequest();
            }

            bool requestedStatus = active.Value;
            int expectedVersion = version.Value;

            var affected = await _auth.Users
                .Where(u =>
                    u.UserId == id &&
                    u.Role.RoleName == "Customer" &&
                    u.CustomerSessionVersion == expectedVersion &&
                    u.IsActive != requestedStatus)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        u => u.IsActive,
                        requestedStatus)
                    .SetProperty(
                        u => u.CustomerSessionVersion,
                        u => u.CustomerSessionVersion + 1));

            if (affected == 0)
            {
                TempData["CustomerError"] =
                    "The account was already updated or is unavailable. Please review its current status.";
            }
            else
            {
                TempData["CustomerSuccess"] =
                    requestedStatus
                        ? "Customer account activated successfully."
                        : "Customer account deactivated successfully.";
            }

            return RedirectToAction(
                nameof(Details),
                new { key = CustomerLink.Encode(_links, id) });
        }
    }
}