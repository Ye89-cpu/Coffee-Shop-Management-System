
using System.Security.Claims;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CashierOrderController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly CashierOrderService _service;

        private readonly ILogger<CashierOrderController> _logger;

        public CashierOrderController(
            CoffeeShopBusinessDbContext context,
            CashierOrderService service,
            ILogger<CashierOrderController> logger)
        {
            _context = context;
            _service = service;
            _logger = logger;
        }

        // =====================================
        // 1. ORDER DASHBOARD
        // =====================================


        [HttpGet]
        public async Task<IActionResult> Index(
            string status = "Pending")
        {
            var allowedStatuses = new[]
            {
    "All",
    "Pending",
    "Confirmed",
    "Completed",
    "Cancelled"
};

            if (!allowedStatuses.Contains(status))
            {
                status = "Pending";
            }

            var query = _context.Orders
                .AsNoTracking()
                .Include(o => o.CafeTable)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Menu)
                .Include(o => o.OrderItems)
                    .ThenInclude(i =>
                        i.OrderIngredientReservations)
                .AsSplitQuery()
                .AsQueryable();

            if (status != "All")
            {
                query = query.Where(o =>
                    o.Status == status);
            }

            var orders = await query
                .OrderByDescending(o =>
                    o.Status == "Pending")
                .ThenByDescending(o => o.OrderedAt)
                .ThenByDescending(o => o.OrderId)
                .Take(100)
                .ToListAsync();

            ViewData["SelectedStatus"] = status;

            ViewData["PendingCount"] =
                await _context.Orders.CountAsync(
                    o => o.Status == "Pending");

            ViewData["ConfirmedCount"] =
                await _context.Orders.CountAsync(
                    o => o.Status == "Confirmed");

            ViewData["CancelledCount"] =
                await _context.Orders.CountAsync(
                    o => o.Status == "Cancelled");

            return View(orders);
        }


        // =====================================
        // 2. CONFIRM ORDER
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            string? userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                userIdValue, out int cashierUserId) ||
                cashierUserId <= 0)
            {
                return Forbid();
            }

            try
            {
                await _service.ConfirmAsync(
                    id, cashierUserId);

                TempData["SuccessMessage"] =
                    $"Order #{id} confirmed. Stock deducted.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Order confirmation failed.");

                TempData["ErrorMessage"] =
                    "Unable to confirm order. Refresh and retry.";
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error confirming order.");

                TempData["ErrorMessage"] =
                    "Database is busy. Refresh and retry.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 3. REJECT ORDER
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            try
            {
                await _service.RejectAsync(id);

                TempData["SuccessMessage"] =
                    $"Order #{id} cancelled. Stock released.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex,
                    "Order cancellation failed.");

                TempData["ErrorMessage"] =
                    "Unable to cancel order. Refresh and retry.";
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex,
                    "Database error cancelling order.");

                TempData["ErrorMessage"] =
                    "Database is busy. Refresh and retry.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
