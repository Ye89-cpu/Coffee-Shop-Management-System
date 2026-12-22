using CoffeeShopTestDb.Data;
using System.Security.Claims;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class SupplierDeliveryController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly SupplierDeliveryService _service;

        private readonly ILogger<SupplierDeliveryController> _logger;

        public SupplierDeliveryController(
            CoffeeShopBusinessDbContext context,
            SupplierDeliveryService service,
            ILogger<SupplierDeliveryController> logger)
        {
            _context = context;
            _service = service;
            _logger = logger;
        }

        // GET: SupplierDelivery/Create
        [HttpGet]
        [Authorize(Roles = "Cashier")]
        public async Task<IActionResult> Create()
        {
            var model = new SupplierDeliveryCreateViewModel();

            await LoadDropdownsAsync(model);

            return View(model);
        }

        // POST: SupplierDelivery/Create
        [HttpPost]
        [Authorize(Roles = "Cashier")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SupplierDeliveryCreateViewModel model)
        {
            string? userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("UserId")?.Value;

            if (!int.TryParse(userIdValue, out int userId)
                || userId <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Cannot identify your user account. Please login again."
                );
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(model);

                return View(model);
            }

            try
            {
                int deliveryId = await _service.CreateAsync(
                    model,
                    userId
                );

                TempData["SuccessMessage"] =
                    $"Delivery #{deliveryId} saved. Inventory updated successfully.";

                return RedirectToAction(nameof(Create));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message
                );
            }

            catch (DbUpdateException ex)
            {
                // Get the actual SQL Server error
                string databaseError = ex.GetBaseException().Message;

                // Log complete error details
                _logger.LogError(
                    ex,
                    "Supplier Delivery Database Error: {DatabaseError}",
                    databaseError
                );

                // TEMPORARY: Show error during development
                ModelState.AddModelError(
                    string.Empty,
                    "DATABASE ERROR: " + databaseError
                );
            }


            await LoadDropdownsAsync(model);

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Cashier")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> ImportExcel(
            IFormFile? file,
            CancellationToken cancellationToken)
        {
            if (file == null)
                return BadRequest(new
                {
                    errors = new[] { "Please select an Excel file." }
                });

            try
            {
                var items = await _service.ImportItemsFromExcelAsync(
                    file,
                    cancellationToken);

                return Json(new { items });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    errors = ex.Message.Split(
                        Environment.NewLine,
                        StringSplitOptions.RemoveEmptyEntries)
                });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Cashier")]
        public IActionResult DownloadExcelTemplate()
        {
            byte[] template = _service.CreateExcelTemplate();

            return File(
                template,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "supplier-delivery-template.xlsx");
        }

        // Load dropdown data
        private async Task LoadDropdownsAsync(
            SupplierDeliveryCreateViewModel model)
        {
            model.SupplierOptions = await _context.Suppliers
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.SupplierId.ToString(),
                    Text = s.Name
                })
                .ToListAsync();

            model.RawItemOptions = await _context.RawItems
                .Where(r => r.IsActive)
                .OrderBy(r => r.Name)
                .Select(r => new SelectListItem
                {
                    Value = r.RawItemId.ToString(),
                    Text = r.Name + " (" + r.BaseUnit + ")"
                })
                .ToListAsync();
        }

        // =====================================
        // SUPPLIER DELIVERY HISTORY
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.SupplierDeliveries
                .Include(d => d.Supplier)
                .Include(d => d.SupplierDeliveryItems)
                .AsNoTracking()
                .AsQueryable();

            // Search supplier or batch
            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(d =>
                    d.Supplier.Name.Contains(keyword) ||
                    d.DeliveredByName.Contains(keyword) ||
                    d.SupplierDeliveryItems.Any(i =>
                        i.BatchNumber != null &&
                        i.BatchNumber.Contains(keyword)));
            }

            // Date filters
            if (fromDate.HasValue)
            {
                query = query.Where(d =>
                    d.DeliveredAt.Date >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                query = query.Where(d =>
                    d.DeliveredAt.Date <= toDate.Value.Date);
            }

            ViewData["Search"] = search;

            ViewData["FromDate"] =
                fromDate?.ToString("yyyy-MM-dd");

            ViewData["ToDate"] =
                toDate?.ToString("yyyy-MM-dd");

            var deliveries = await query
                .OrderByDescending(d => d.DeliveredAt)
                .ThenByDescending(d => d.SupplierDeliveryId)
                .Take(200)
                .ToListAsync();

            return View(deliveries);
        }

        // =====================================
        // SUPPLIER DELIVERY DETAILS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Details(
            int id,
            [FromServices] CoffeeShopDbContext authContext)
        {
            var delivery = await _context.SupplierDeliveries
                .Include(d => d.Supplier)
                .Include(d => d.SupplierDeliveryItems)
                .ThenInclude(i => i.RawItem)
                .AsNoTracking()
                .FirstOrDefaultAsync(d =>
                    d.SupplierDeliveryId == id);

            if (delivery == null)
                return NotFound();

            var staffName = await authContext.Users
                .Where(u => u.UserId == delivery.RecordedByUserId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();

            ViewData["RecordedBy"] =
                staffName ?? "Unknown User";

            return View(delivery);
        }

    }
}
