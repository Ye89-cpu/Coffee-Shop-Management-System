using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerMenuController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly MenuAvailabilityService
            _availabilityService;

        private readonly OrderReservationService
            _reservationService;

        private readonly ILogger<CustomerMenuController>
            _logger;

        private readonly ITimeLimitedDataProtector _tracking;
        private readonly IDataProtector _checkout;

        private string IssueTicket(int id, Guid requestId)
            => _tracking.Protect($"{id}:{requestId:N}", TimeSpan.FromHours(24));

        private bool TryTicket(string? ticket, out int id, out Guid requestId)
        {
            id = 0;
            requestId = default;
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > 1024) return false;
            try
            {
                var parts = _tracking.Unprotect(ticket).Split(':');
                return parts.Length == 2 && int.TryParse(parts[0], out id) && id > 0
                    && Guid.TryParseExact(parts[1], "N", out requestId) && requestId != Guid.Empty;
            }
            catch (Exception e) when (e is CryptographicException or FormatException)
            {
                return false;
            }
        }

        private async Task<int?> TrackingCustomerAsync()
        {
            var auth = await HttpContext.AuthenticateAsync("CustomerScheme");
            if (auth.Succeeded && auth.Principal?.IsInRole("Customer") == true &&
                int.TryParse(auth.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return id;
            return null;
        }

        public CustomerMenuController(
            IDataProtectionProvider protection,
            CoffeeShopBusinessDbContext context,
            MenuAvailabilityService availabilityService,
            OrderReservationService reservationService,
            ILogger<CustomerMenuController> logger)
        {
            _checkout = protection.CreateProtector("YncCafe.QrCheckout.v1");
            _tracking = protection.CreateProtector("YncCafe.OrderTracking.v1").ToTimeLimitedDataProtector();
            _context = context;
            _availabilityService = availabilityService;
            _reservationService = reservationService;
            _logger = logger;
        }

        // =====================================
        // 1. CUSTOMER MENU
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(string? token)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var table = await FindTableAsync(token);

            if (table == null)
            {
                return NotFound(
                    "Invalid or inactive table QR code.");
            }

            var model = await BuildMenuAsync(
                table, Guid.NewGuid());

            Response.Headers["Server-Timing"] = $"menu;dur={watch.ElapsedMilliseconds}";
            _logger.LogInformation("QR menu data ready in {ElapsedMs} ms", watch.ElapsedMilliseconds);
            return View(model);
        }

        // =====================================
        // 2. LIVE CART STOCK CHECK
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Check(
            [FromForm] CustomerCartRequest request)
        {
            if (!ModelState.IsValid || request.Lines == null || request.Lines.Any(l => l == null || l.ExtraIds == null))
            {
                _logger.LogWarning("QR stock check failed form validation. Invalid field count {Count}", ModelState.ErrorCount);
                return BadRequest(new { code = "FORM" });
            }
            if (request.RequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.Token))
                return BadRequest(new { code = "SESSION" });

            if (!request.Lines.Any(l => l.Quantity > 0))
                return Json(new { canOrder = false, hasSelection = false, message = "Choose an item to check stock." });

            try
            {
                // Reuse the checkout planner for both ordinary and customized selections.
                // Preview validates table, prices and batch availability without saving an order.
                await _reservationService.CheckChoicesAsync(request);
                return Json(new { canOrder = true, hasSelection = true, message = "Stock checked for this selection." });
            }
            catch (OrderReservationException ex)
            {
                return Json(new { canOrder = false, hasSelection = true, message = ex.Message });
            }
            catch (Exception ex) when (ex is SqlException or InvalidOperationException or OverflowException)
            {
                _logger.LogError(ex, "QR stock check failed. Reference {Reference}", HttpContext.TraceIdentifier);
                return StatusCode(503, new { code = "STOCK", reference = HttpContext.TraceIdentifier });
            }
        }

        // =====================================
        // 3. PLACE CUSTOMER ORDER
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(
            CustomerCartRequest request,
            [FromForm] string? checkoutProof,
            [FromForm] bool redeem = false)
        {
            if (!ModelState.IsValid)
                return BadRequest("Invalid cart.");

            try
            {
                // Only the authenticated customer cookie determines order ownership.
                var customerUserId = await TrackingCustomerAsync();
                var owner = customerUserId?.ToString() ?? "guest";
                bool matches = false;
                if (!string.IsNullOrWhiteSpace(checkoutProof) && checkoutProof.Length <= 2048)
                {
                    try
                    {
                        matches = _checkout.Unprotect(checkoutProof) ==
                            $"{request.RequestId:N}|{owner}|{request.Token}";
                    }
                    catch (Exception e) when (e is CryptographicException or FormatException)
                    {
                        matches = false;
                    }
                }
                if (!matches || (redeem && customerUserId == null))
                {
                    var table = await FindTableAsync(request.Token);
                    if (table == null) return NotFound();
                    ViewData["OrderError"] = "Your sign-in changed. No order was sent. Check your account and select your items again.";
                    return View("Index", await BuildMenuAsync(table, Guid.NewGuid()));
                }

                // Place QR order

                _logger.LogInformation(
                    "Reward order check: Redeem={Redeem}, CustomerId={CustomerId}",
                    redeem,
                    customerUserId);

                var receipt = await _reservationService
                    .PlaceOrderAsync(
                        request,
                        customerUserId,
                        redeem);

                return RedirectToAction(nameof(Track),
                    new { ticket = IssueTicket(receipt.OrderId, receipt.RequestId) });
            }
            catch (OrderReservationException ex)
            {
                var table =
                    await FindTableAsync(request.Token);

                if (table == null)
                    return NotFound();

                var model = await BuildMenuAsync(
                    table,
                    request.RequestId == Guid.Empty
                        ? Guid.NewGuid()
                        : request.RequestId);

                if (request.Lines.Any(l => l.Quantity > 0 && (l.SizeId != 0 || l.ExtraIds.Count > 0)) ||
                request.Lines.Where(l => l.Quantity > 0).GroupBy(l => l.MenuId).Any(g => g.Count() > 1))
                {
                    ViewData["OrderError"] = ex.Message + " Cart reset. Please reselect your options.";
                    return View("Index", model);
                }

                foreach (var line in request.Lines)
                {
                    if (line.Quantity > 0 &&
                        line.Quantity <= 1000)
                    {
                        model.SelectedQuantities[line.MenuId]
                            = line.Quantity;
                    }
                }

                ViewData["OrderError"] = ex.Message;

                return View("Index", model);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to save customer order.");

                return StatusCode(
                    503,
                    "Order could not be verified. " +
                    "Return to the same cart and retry.");
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error while placing order.");

                return StatusCode(
                    503,
                    "Ordering is temporarily unavailable. " +
                    "Return to the same cart and retry.");
            }
        }

        // =====================================
        // 4. CUSTOMER ORDER TRACKING PAGE
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Track(
            string? ticket)
        {
            if (!TryTicket(ticket, out var id, out var requestId))
                return NotFound();

            var viewer = await TrackingCustomerAsync();

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.CafeTable)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Menu)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.OrderIngredientReservations)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o =>
                    o.OrderId == id &&
                    o.ClientRequestId == requestId &&
                    (o.CustomerUserId == null || o.CustomerUserId == viewer));

            if (order == null || order.CafeTable == null)
                return NotFound();

            DateTime? reservedUntil = order.OrderItems
                .SelectMany(i => i.OrderIngredientReservations)
                .Select(r => r.ExpiresAt)
                .Min();

            var model = new CustomerOrderTrackingViewModel
            {
                OrderId = order.OrderId,
                RequestId = requestId,
                TableNumber = order.CafeTable.TableNumber,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                OrderedAt = order.OrderedAt,
                ReservedUntil = reservedUntil,
                Items = order.OrderItems
                    .OrderBy(i => i.OrderItemId)
                    .Select(i => new CustomerOrderTrackingLineViewModel
                    {
                        Name = i.Menu.Name + (i.OptionSummary == null ? "" : " · " + i.OptionSummary),
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        Subtotal = i.Subtotal ?? (i.Quantity * i.UnitPrice)
                    })
                    .ToList()
            };

            ViewData["MemberOrder"] = order.CustomerUserId.HasValue;
            ViewData["TrackingTicket"] = ticket;
            return View("Track", model);
        }

        // =====================================
        // 5. CUSTOMER ORDER STATUS API
        // =====================================

        [HttpGet]
        public async Task<IActionResult> TrackStatus(
            string? ticket)
        {
            if (!TryTicket(ticket, out var id, out var requestId))
                return NotFound();

            var viewer = await TrackingCustomerAsync();

            var order = await _context.Orders
                .AsNoTracking()
                .Where(o =>
                    o.OrderId == id &&
                    o.ClientRequestId == requestId &&
                    (o.CustomerUserId == null || o.CustomerUserId == viewer))
                .Select(o => new
                {
                    o.Status,
                    o.TotalAmount
                })
                .FirstOrDefaultAsync();

            if (order == null)
                return NotFound();

            return Json(new
            {
                status = order.Status,
                totalAmount = order.TotalAmount
            });
        }

        // =====================================
        // 6. FIND TABLE BY QR TOKEN
        // =====================================

        private async Task<CafeTable?> FindTableAsync(
            string? token)
        {
            if (string.IsNullOrWhiteSpace(token) ||
                token.Length > 100)
            {
                return null;
            }

            return await _context.CafeTables
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.Qrtoken == token &&
                    t.IsActive);
        }

        // =====================================
        // 7. BUILD CUSTOMER MENU
        // =====================================

        private async Task<CustomerMenuViewModel>
            BuildMenuAsync(CafeTable table, Guid requestId)
        {
            var availability =
                await _availabilityService.EvaluateAsync(
                    Array.Empty<MenuOrderLineInput>());

            return new CustomerMenuViewModel
            {
                CafeTableId = table.CafeTableId,

                TableNumber = table.TableNumber,

                Token = table.Qrtoken,

                RequestId = requestId,

                Menus = await MenuCatalog.CardsAsync(_context, availability)
            };
        }
    }
}