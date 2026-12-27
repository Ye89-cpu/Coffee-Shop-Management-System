using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.ViewModels.Customer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using System.Security.Claims;
using System.Data;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(
        AuthenticationSchemes = "CustomerScheme",
        Roles = "Customer")]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerReviewController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _db;

        private readonly CoffeeShopDbContext _auth;

        private readonly ILogger<CustomerReviewController>
            _logger;

        public CustomerReviewController(
            CoffeeShopBusinessDbContext db,
            CoffeeShopDbContext auth,
            ILogger<CustomerReviewController> logger)
        {
            _db = db;

            _auth = auth;

            _logger = logger;
        }

        // =====================================
        // CURRENT CUSTOMER
        // =====================================

        private async Task<int?> GetCustomerIdAsync()
        {
            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int userId))
                return null;

            bool active = await _auth.Users
                .AsNoTracking()
                .AnyAsync(x =>
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Customer");

            return active ? userId : null;
        }

        // =====================================
        // MY REVIEWS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
                return Unauthorized();

            var orders = await _db.Orders
                .AsNoTracking()
                .Where(x =>
                    x.CustomerUserId == customerId.Value &&
                    x.Status == "Completed")
                .OrderByDescending(x => x.OrderedAt)
                .Select(x => new ReviewOrderViewModel
                {
                    OrderId = x.OrderId,

                    OrderedAt = x.OrderedAt,

                    TotalAmount = x.TotalAmount,

                    MenuNames = x.OrderItems
                        .Select(i => i.Menu.Name)
                        .ToList()
                })
                .ToListAsync();

            var reviews = await _db.CustomerReviews
                .AsNoTracking()
                .Where(x =>
                    x.CustomerUserId == customerId.Value)
                .ToDictionaryAsync(x => x.OrderId);

            foreach (var order in orders)
            {
                if (reviews.TryGetValue(
                    order.OrderId,
                    out var review))
                {
                    order.HasReview = true;

                    order.ReviewId = review.ReviewId;

                    order.Rating = review.Rating;

                    order.ReviewText = review.ReviewText;

                    order.Status = review.Status;

                    order.AdminReply = review.AdminReply;

                    order.ReviewedAt = review.CreatedAt;
                }
            }

            return View(orders);
        }

        // =====================================
        // SUBMIT REVIEW
        // =====================================

        [HttpPost]
        [RequestSizeLimit(32 * 1024)]
        public async Task<IActionResult> Submit(
            CreateReviewViewModel model)
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
                return Unauthorized();

            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(model.ReviewText) ||
                model.ReviewText.Trim().Length < 10)
            {
                TempData["ReviewError"] =
                    "Please select a rating and enter " +
                    "a review of at least 10 characters.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // Verify order ownership and status

                bool validOrder = await _db.Orders
                    .AnyAsync(x =>
                        x.OrderId == model.OrderId &&
                        x.CustomerUserId == customerId.Value &&
                        x.Status == "Completed");

                if (!validOrder)
                {
                    TempData["ReviewError"] =
                        "This order is not eligible for review.";

                    return RedirectToAction(nameof(Index));
                }

                // Prevent duplicate review

                bool exists = await _db.CustomerReviews
                    .AnyAsync(x =>
                        x.OrderId == model.OrderId);

                if (exists)
                {
                    TempData["ReviewError"] =
                        "You have already reviewed this order.";

                    return RedirectToAction(nameof(Index));
                }

                var review = new CustomerReview
                {
                    OrderId = model.OrderId,

                    CustomerUserId = customerId.Value,

                    Rating = model.Rating,

                    ReviewText = model.ReviewText.Trim(),

                    ShowProfile = model.ShowProfile,

                    Status = "Pending",

                    CreatedAt = DateTime.Now
                };

                _db.CustomerReviews.Add(review);

                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["ReviewSuccess"] =
                    "Thank you! Your review has been " +
                    "submitted for approval.";
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 2601 ||
                       sql.Number == 2627))
            {
                TempData["ReviewError"] =
                    "This order has already been reviewed.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Customer review save failed.");

                TempData["ReviewError"] =
                    "Unable to submit your review.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}