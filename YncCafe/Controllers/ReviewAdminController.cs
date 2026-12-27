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
    [AutoValidateAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ReviewAdminController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _db;

        private readonly CoffeeShopDbContext _auth;

        public ReviewAdminController(
            CoffeeShopBusinessDbContext db,
            CoffeeShopDbContext auth)
        {
            _db = db;
            _auth = auth;
        }

        // =====================================
        // REVIEW DASHBOARD
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            int? rating,
            int page = 1)
        {
            const int pageSize = 15;

            var query = _db.CustomerReviews
                .AsNoTracking();

            var model = new ReviewDashboardViewModel
            {
                TotalReviews = await query.CountAsync(),

                PendingReviews = await query
                    .CountAsync(x =>
                        x.Status == "Pending"),

                ApprovedReviews = await query
                    .CountAsync(x =>
                        x.Status == "Approved"),

                RejectedReviews = await query
                    .CountAsync(x =>
                        x.Status == "Rejected"),

                HiddenReviews = await query
                    .CountAsync(x =>
                        x.Status == "Hidden"),

                AverageRating = await query
                    .Where(x => x.Status == "Approved")
                    .AverageAsync(x =>
                        (double?)x.Rating) ?? 0,

                Search = search,

                Status = status,

                Rating = rating
            };

            // Search

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                var userIds = await _auth.Users
                    .AsNoTracking()
                    .Where(x =>
                        x.FullName.Contains(search) ||
                        x.Email.Contains(search))
                    .Select(x => x.UserId)
                    .ToListAsync();

                int.TryParse(
                    search.TrimStart('#'),
                    out int orderId);

                query = query.Where(x =>
                    x.ReviewText.Contains(search) ||
                    userIds.Contains(x.CustomerUserId) ||
                    x.OrderId == orderId);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x =>
                    x.Status == status);
            }

            if (rating.HasValue &&
                rating.Value >= 1 &&
                rating.Value <= 5)
            {
                query = query.Where(x =>
                    x.Rating == rating.Value);
            }

            int total = await query.CountAsync();

            model.TotalPages = Math.Max(
                1,
                (int)Math.Ceiling(
                    total / (double)pageSize));

            model.CurrentPage = Math.Clamp(
                page,
                1,
                model.TotalPages);

            var reviews = await query
                .OrderByDescending(x =>
                    x.Status == "Pending")
                .ThenByDescending(x =>
                    x.CreatedAt)
                .ThenByDescending(x =>
                    x.ReviewId)
                .Skip((model.CurrentPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var customerIds = reviews
                .Select(x => x.CustomerUserId)
                .Distinct()
                .ToList();

            var names = await _auth.Users
                .AsNoTracking()
                .Where(x =>
                    customerIds.Contains(x.UserId))
                .ToDictionaryAsync(
                    x => x.UserId,
                    x => x.FullName);

            model.Reviews = reviews
                .Select(x => new ReviewCardViewModel
                {
                    ReviewId = x.ReviewId,

                    OrderId = x.OrderId,

                    CustomerUserId = x.CustomerUserId,

                    FullName = names.GetValueOrDefault(
                        x.CustomerUserId,
                        "Customer"),

                    Rating = x.Rating,

                    ReviewText = x.ReviewText,

                    Status = x.Status,

                    AdminReply = x.AdminReply,

                    ShowProfile = x.ShowProfile,

                    CreatedAt = x.CreatedAt,

                    RowVersion = x.RowVersion
                })
                .ToList();

            return View(model);
        }

        // =====================================
        // APPROVE / REJECT / HIDE / REPLY
        // =====================================

        [HttpPost]
        public async Task<IActionResult> Moderate(
            ReviewModerationViewModel model)
        {
            string[] allowed =
            {
                "Pending",
                "Approved",
                "Rejected",
                "Hidden"
            };

            if (!ModelState.IsValid ||
                !allowed.Contains(model.Status))
            {
                TempData["ReviewAdminError"] =
                    "Please check the review status and reply.";

                return RedirectToAction(nameof(Index));
            }

            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int adminId))
                return Unauthorized();

            bool activeAdmin = await _auth.Users
                .AnyAsync(x =>
                    x.UserId == adminId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Admin");

            if (!activeAdmin)
                return Forbid();

            var review = await _db.CustomerReviews
                .FirstOrDefaultAsync(x =>
                    x.ReviewId == model.ReviewId);

            if (review == null)
                return NotFound();

            byte[] submittedVersion;

            try
            {
                submittedVersion =
                    Convert.FromBase64String(model.Version);
            }
            catch (FormatException)
            {
                return BadRequest("Invalid review version.");
            }

            if (!review.RowVersion.SequenceEqual(
                submittedVersion))
            {
                TempData["ReviewAdminError"] =
                    "Another administrator updated this review. " +
                    "Please check it again.";

                return RedirectToAction(nameof(Index));
            }

            if (model.Status == "Approved")
            {
                bool eligible = await _db.Orders
                    .AnyAsync(x =>
                        x.OrderId == review.OrderId &&
                        x.CustomerUserId ==
                            review.CustomerUserId &&
                        x.Status == "Completed");

                if (!eligible)
                {
                    TempData["ReviewAdminError"] =
                        "This order is no longer eligible.";

                    return RedirectToAction(nameof(Index));
                }
            }

            review.Status = model.Status;

            review.AdminReply =
                string.IsNullOrWhiteSpace(model.AdminReply)
                    ? null
                    : model.AdminReply.Trim();

            review.ReviewedByUserId = adminId;

            review.ReviewedAt = DateTime.Now;

            review.UpdatedAt = DateTime.Now;

            try
            {
                await _db.SaveChangesAsync();

                TempData["ReviewAdminSuccess"] =
                    "Review updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["ReviewAdminError"] =
                    "This review was updated by another admin.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}