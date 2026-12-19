using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class SupplierController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public SupplierController(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // ==================================
        // SUPPLIER LIST
        // ==================================

        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Suppliers
                .AsNoTracking();

            // Cashier can only view active suppliers
            if (!User.IsInRole("Admin"))
            {
                query = query.Where(s => s.IsActive);
            }

            // Search supplier
            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(s =>
                    s.Name.Contains(keyword) ||
                    (s.Phone != null &&
                     s.Phone.Contains(keyword))
                );
            }

            ViewData["Search"] = search;

            var suppliers = await query
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(suppliers);
        }

        // ==================================
        // CREATE SUPPLIER - GET
        // ==================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new SupplierFormViewModel());
        }

        // ==================================
        // CREATE SUPPLIER - POST
        // ==================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SupplierFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var supplier = new Supplier
            {
                Name = model.Name.Trim(),

                Phone = Clean(model.Phone),

                Address = Clean(model.Address),

                IsActive = true
            };

            _context.Suppliers.Add(supplier);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Supplier created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==================================
        // EDIT SUPPLIER - GET
        // ==================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var supplier = await _context.Suppliers
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            var model = new SupplierFormViewModel
            {
                SupplierId = supplier.SupplierId,
                Name = supplier.Name,
                Phone = supplier.Phone,
                Address = supplier.Address
            };

            return View(model);
        }

        // ==================================
        // EDIT SUPPLIER - POST
        // ==================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            SupplierFormViewModel model)
        {
            if (id != model.SupplierId)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            supplier.Name = model.Name.Trim();

            supplier.Phone = Clean(model.Phone);

            supplier.Address = Clean(model.Address);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Supplier updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==================================
        // ACTIVATE / DEACTIVATE SUPPLIER
        // ==================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var supplier = await _context.Suppliers
                .FirstOrDefaultAsync(s =>
                    s.SupplierId == id);

            if (supplier == null)
            {
                return NotFound();
            }

            supplier.IsActive = !supplier.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                supplier.IsActive
                    ? "Supplier activated successfully."
                    : "Supplier deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==================================
        // CLEAN OPTIONAL FIELDS
        // ==================================

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }
    }
}
