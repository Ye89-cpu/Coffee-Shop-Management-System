
using System.Security.Claims;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Services;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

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
    public class PaymentController : Controller
    {
        private readonly CoffeeShopBusinessDbContext
            _context;

        private readonly CoffeeShopDbContext
            _accountContext;

        private readonly PaymentService _service;

        private readonly ILogger<PaymentController>
            _logger;

        public PaymentController(
            CoffeeShopBusinessDbContext context,
            CoffeeShopDbContext accountContext,
            PaymentService service,
            ILogger<PaymentController> logger)
        {
            _context = context;
            _accountContext = accountContext;
            _service = service;
            _logger = logger;
        }

        // =====================================
        // 1. PAYMENT DASHBOARD
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.CafeTable)
                .Where(o =>
                    o.Status == "Confirmed" &&
                    !o.Payments.Any())
                .OrderBy(o => o.OrderedAt)
                .ToListAsync();

            return View(orders);
        }

        // =====================================
        // 2. OPEN PAYMENT FORM
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Create(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.CafeTable)
                .FirstOrDefaultAsync(o =>
                    o.OrderId == id);

            if (order == null)
                return NotFound();

            var payment = await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.OrderId == id);

            if (payment != null)
            {
                return RedirectToAction(
                    nameof(Receipt),
                    new { id = payment.PaymentId });
            }

            if (order.Status != "Confirmed")
            {
                TempData["ErrorMessage"] =
                    "This order is not ready for payment.";

                return RedirectToAction("Index", "CashierOrder", new { status = "Confirmed" });
            }

            var model = new PaymentFormViewModel
            {
                OrderId = order.OrderId,

                TableNumber =
                    order.CafeTable?.TableNumber
                    ?? "Counter",

                TotalAmount = order.TotalAmount,

                Method = "Cash"
            };

            return View(model);
        }

        // =====================================
        // 3. COMPLETE PAYMENT
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PaymentFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Invalid payment information.";

                return RedirectToAction(
                    nameof(Create),
                    new { id = model.OrderId });
            }

            string? userIdValue =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                userIdValue, out int userId) ||
                userId <= 0)
            {
                return Forbid();
            }

            bool activeStaff =
                await _accountContext.Users
                    .AnyAsync(u =>
                        u.UserId == userId &&
                        u.IsActive &&
                        u.Role.IsActive &&
                        (u.Role.RoleName == "Admin" ||
                         u.Role.RoleName == "Cashier"));

            if (!activeStaff)
                return Forbid();

            try
            {
                int paymentId =
                    await _service.CompletePaymentAsync(
                        model, userId);

                return RedirectToAction(
                    nameof(Receipt),
                    new { id = paymentId });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] =
                    ex.Message;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Payment save failed.");

                TempData["ErrorMessage"] =
                    "Payment could not be saved. " +
                    "Check payment history before retrying.";
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error during payment.");

                TempData["ErrorMessage"] =
                    "Database is busy. " +
                    "Check payment history before retrying.";
            }

            return RedirectToAction(
                nameof(Create),
                new { id = model.OrderId });
        }

        // =====================================
        // 4. PAYMENT HISTORY
        // =====================================

        [HttpGet]
        public async Task<IActionResult> History(DateTime? from, DateTime? to,
            int pageNumber = 1, string? filter = null, int? number = null)
        {
            if (!ModelState.IsValid || !PaymentList.Valid(from,to,filter,number))
                return BadRequest("Check the date range, record number and filter.");
            return View(await PaymentList.LoadAsync(_context,from,to,pageNumber,filter,number,false));
        }

        // =====================================
        // 5. PRINTABLE RECEIPT
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Receipt(int id, [FromServices] CounterAccess access)
        {
            var payment = await _context.Payments
                .AsNoTracking()
                .Include(p => p.Refunds)
                .AsSplitQuery()
                .Include(p => p.Order)
                    .ThenInclude(o => o.CafeTable)
                .Include(p => p.Order)
                    .ThenInclude(o => o.OrderItems)
                    .ThenInclude(i => i.Menu)
                .FirstOrDefaultAsync(p =>
                    p.PaymentId == id);

            if (payment == null)
                return NotFound();

            if (!User.IsInRole("Admin") && !access.Has(CounterAccess.History) &&
                (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int staff) ||
                 payment.ReceivedByUserId != staff)) return Forbid();

            if (payment.ReceivedByUserId.HasValue)
            {
                ViewData["CashierName"] =
                    await _accountContext.Users
                        .Where(u =>
                            u.UserId ==
                            payment.ReceivedByUserId.Value)
                        .Select(u => u.FullName)
                        .FirstOrDefaultAsync();
            }

            return View(payment);
        }
    }
}
