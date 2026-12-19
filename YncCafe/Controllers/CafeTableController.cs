
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.WebUtilities;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class CafeTableController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;
        private readonly QrCodeService _qrService;
        private readonly IConfiguration _configuration;

        public CafeTableController(
            CoffeeShopBusinessDbContext context,
            QrCodeService qrService,
            IConfiguration configuration)
        {
            _context = context;
            _qrService = qrService;
            _configuration = configuration;
        }

        // =====================================
        // 1. TABLE LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var tables = await _context.CafeTables
                .AsNoTracking()
                .OrderBy(t => t.TableNumber)
                .ToListAsync();

            return View(tables);
        }

        // =====================================
        // 2. CREATE - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(
                "Form",
                new CafeTableFormViewModel());
        }

        // =====================================
        // 3. CREATE - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CafeTableFormViewModel model)
        {
            model.CafeTableId = 0;

            if (!ModelState.IsValid)
                return View("Form", model);

            string tableNumber =
                model.TableNumber.Trim();

            bool exists = await _context.CafeTables
                .AnyAsync(t =>
                    t.TableNumber == tableNumber);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.TableNumber),
                    "This table number already exists.");

                return View("Form", model);
            }

            var table = new CafeTable
            {
                TableNumber = tableNumber,
                Qrtoken = _qrService.GenerateToken(),
                IsActive = true
            };

            _context.CafeTables.Add(table);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                    (sql.Number == 2601 ||
                     sql.Number == 2627))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Duplicate table or token. Please try again.");

                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Cafe table created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 4. EDIT - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var table = await _context.CafeTables
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.CafeTableId == id);

            if (table == null)
                return NotFound();

            return View("Form",
                new CafeTableFormViewModel
                {
                    CafeTableId = table.CafeTableId,
                    TableNumber = table.TableNumber
                });
        }

        // =====================================
        // 5. EDIT - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            CafeTableFormViewModel model)
        {
            if (id != model.CafeTableId)
                return BadRequest();

            var table = await _context.CafeTables
                .FirstOrDefaultAsync(t =>
                    t.CafeTableId == id);

            if (table == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View("Form", model);

            string tableNumber =
                model.TableNumber.Trim();

            bool exists = await _context.CafeTables
                .AnyAsync(t =>
                    t.TableNumber == tableNumber &&
                    t.CafeTableId != id);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.TableNumber),
                    "This table number already exists.");

                return View("Form", model);
            }

            table.TableNumber = tableNumber;

            // Keep the existing QR token unchanged

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                    (sql.Number == 2601 ||
                     sql.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(model.TableNumber),
                    "This table number already exists.");

                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Table updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. ENABLE / DISABLE TABLE
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            int id,
            bool? isActive)
        {
            if (!ModelState.IsValid ||
                !isActive.HasValue)
            {
                return BadRequest();
            }

            var table = await _context.CafeTables
                .FirstOrDefaultAsync(t =>
                    t.CafeTableId == id);

            if (table == null)
                return NotFound();

            table.IsActive = isActive.Value;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                table.IsActive
                ? "Table enabled successfully."
                : "Table disabled successfully.";

            return RedirectToAction(nameof(Index));
        }


        // =====================================
        // 7. GENERATE QR CODE IMAGE
        // =====================================

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> QrCode(int id)
        {
            var table = await _context.CafeTables
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.CafeTableId == id &&
                    t.IsActive);

            if (table == null)
            {
                return NotFound("Active table not found.");
            }

            string? url = BuildCustomerUrl(table);

            if (string.IsNullOrWhiteSpace(url))
            {
                return BadRequest(
                    "Invalid QR ordering BaseUrl or token.");
            }

            byte[] image = _qrService.GenerateQrCode(url);

            return File(image, "image/png");
        }

        // =====================================
        // 8. PRINT QR CODE
        // =====================================

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Print(int id)
        {
            var table = await _context.CafeTables
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.CafeTableId == id &&
                    t.IsActive);

            if (table == null)
            {
                return NotFound("Active table not found.");
            }

            string? url = BuildCustomerUrl(table);

            if (string.IsNullOrWhiteSpace(url))
            {
                return BadRequest(
                    "Invalid QR ordering BaseUrl or token.");
            }

            ViewData["CustomerUrl"] = url;

            return View(table);
        }

        // =====================================
        // 9. BUILD CUSTOMER ORDERING URL
        // =====================================

        private string? BuildCustomerUrl(CafeTable table)
        {
            string? baseUrl =
                _configuration["QrOrdering:BaseUrl"];

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                return null;
            }

            if (!Uri.TryCreate(
                baseUrl.Trim(),
                UriKind.Absolute,
                out var baseUri))
            {
                return null;
            }

            if (baseUri.Scheme != "http" &&
                baseUri.Scheme != "https")
            {
                return null;
            }

            if (baseUri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(baseUri.Query) ||
                !string.IsNullOrEmpty(baseUri.Fragment) ||
                !string.IsNullOrEmpty(baseUri.UserInfo))
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(table.Qrtoken))
            {
                return null;
            }

            string customerUrl =
                baseUri.GetLeftPart(UriPartial.Authority) +
                "/CustomerMenu/Index";

            return QueryHelpers.AddQueryString(
                customerUrl,
                "token",
                table.Qrtoken
            );
        }
    }
}
