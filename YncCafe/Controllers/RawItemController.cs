using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class RawItemController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public RawItemController(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. RAW ITEM LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? typeId)
        {
            var query = _context.RawItems
                .Include(r => r.RawItemType)
                .Include(r => r.Inventory)
                .AsNoTracking()
                .AsQueryable();

            // Cashier can only view active items
            if (!User.IsInRole("Admin"))
            {
                query = query.Where(r => r.IsActive);
            }

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(r =>
                    r.Name.Contains(keyword));
            }

            // Category filter
            if (typeId.HasValue && typeId.Value > 0)
            {
                query = query.Where(r =>
                    r.RawItemTypeId == typeId.Value);
            }

            await LoadTypesAsync(typeId);

            ViewData["Search"] = search;

            var rawItems = await query
                .OrderBy(r => r.RawItemType.Name)
                .ThenBy(r => r.Name)
                .ToListAsync();

            return View(rawItems);
        }

        // =====================================
        // 2. CREATE RAW ITEM - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadTypesAsync();

            return View(new RawItemCreateViewModel());
        }

        // =====================================
        // 3. CREATE RAW ITEM - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            RawItemCreateViewModel model)
        {
            var rawItem = await CreateRawItemAsync(model);

            if (rawItem == null)
            {
                await LoadTypesAsync(model.RawItemTypeId);

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Raw item created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 3b. QUICK CREATE RAW ITEM - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickCreate(
            RawItemCreateViewModel model)
        {
            model.IsFinishedProduct = false;

            var rawItem = await CreateRawItemAsync(model);

            if (rawItem == null)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e =>
                        string.IsNullOrWhiteSpace(e.ErrorMessage)
                            ? "Invalid input."
                            : e.ErrorMessage)
                    .ToList();

                return BadRequest(new
                {
                    errors
                });
            }

            return Json(new
            {
                rawItemId = rawItem.RawItemId,
                name = rawItem.Name,
                baseUnit = rawItem.BaseUnit
            });
        }

        // =====================================
        // 4. EDIT RAW ITEM - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var rawItem = await _context.RawItems
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == id);

            if (rawItem == null)
                return NotFound();

            var model = new RawItemEditViewModel
            {
                RawItemId = rawItem.RawItemId,

                RawItemTypeId = rawItem.RawItemTypeId,

                Name = rawItem.Name,

                ReorderLevel = rawItem.ReorderLevel
            };

            ViewData["BaseUnit"] = rawItem.BaseUnit;
            ViewData["UnitCost"] = rawItem.UnitCost;

            await LoadTypesAsync(model.RawItemTypeId);

            return View(model);
        }

        // =====================================
        // 5. EDIT RAW ITEM - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            RawItemEditViewModel model)
        {
            if (id != model.RawItemId)
                return BadRequest();

            var rawItem = await _context.RawItems
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == id);

            if (rawItem == null)
                return NotFound();

            ViewData["BaseUnit"] = rawItem.BaseUnit;
            ViewData["UnitCost"] = rawItem.UnitCost;

            await ValidateRawItemAsync(model, id);

            if (!ModelState.IsValid)
            {
                await LoadTypesAsync(model.RawItemTypeId);
                return View(model);
            }

            rawItem.Name = model.Name.Trim();

            rawItem.RawItemTypeId = model.RawItemTypeId;

            rawItem.ReorderLevel = model.ReorderLevel;

            // BaseUnit and UnitCost are not changed here.

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql
                      && (sql.Number == 2601 || sql.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This raw item already exists in the category.");

                await LoadTypesAsync(model.RawItemTypeId);
                return View(model);
            }

            TempData["SuccessMessage"] =
                "Raw item updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. ACTIVATE / DEACTIVATE
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            int id,
            bool isActive)
        {
            var rawItem = await _context.RawItems
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == id);

            if (rawItem == null)
                return NotFound();

            rawItem.IsActive = isActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                isActive
                ? "Raw item activated successfully."
                : "Raw item deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 7. VALIDATE RAW ITEM
        // =====================================

        private async Task ValidateRawItemAsync(
            RawItemFormViewModel model,
            int? excludeId = null)
        {
            bool typeExists = await _context.RawItemTypes
                .AnyAsync(t =>
                    t.RawItemTypeId == model.RawItemTypeId);

            if (!typeExists)
            {
                ModelState.AddModelError(
                    nameof(model.RawItemTypeId),
                    "Invalid raw item category.");
            }

            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                string name = model.Name.Trim();

                bool exists = await _context.RawItems
                    .AnyAsync(r =>
                        r.RawItemTypeId == model.RawItemTypeId
                        && r.Name == name
                        && (!excludeId.HasValue
                            || r.RawItemId != excludeId.Value));

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.Name),
                        "This raw item already exists.");
                }
            }

            if (decimal.Round(model.ReorderLevel, 3)
                != model.ReorderLevel)
            {
                ModelState.AddModelError(
                    nameof(model.ReorderLevel),
                    "Reorder level allows only 3 decimal places.");
            }
        }

        // =====================================
        // 8. LOAD CATEGORY DROPDOWN
        // =====================================

        private async Task LoadTypesAsync(
            int? selectedId = null)
        {
            var types = await _context.RawItemTypes
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .ToListAsync();

            ViewBag.RawItemTypes = new SelectList(
                types,
                "RawItemTypeId",
                "Name",
                selectedId
            );
        }

        // =====================================
        // 9. SHARED CREATE HELPER
        // =====================================

        private async Task<RawItem?> CreateRawItemAsync(
            RawItemCreateViewModel model)
        {
            await ValidateRawItemAsync(model);

            string[] allowedUnits =
            {
                "kg", "g", "L", "ml", "pcs"
            };

            string baseUnit =
                model.BaseUnit?.Trim() ?? string.Empty;

            if (!allowedUnits.Contains(baseUnit))
            {
                ModelState.AddModelError(
                    nameof(model.BaseUnit),
                    "Please select a valid base unit.");
            }

            if (decimal.Round(model.UnitCost, 2)
                != model.UnitCost)
            {
                ModelState.AddModelError(
                    nameof(model.UnitCost),
                    "Unit cost allows only 2 decimal places.");
            }

            if (!ModelState.IsValid)
                return null;

            var rawItem = new RawItem
            {
                RawItemTypeId = model.RawItemTypeId,

                Name = model.Name.Trim(),

                BaseUnit = baseUnit,

                UnitCost = model.UnitCost,

                ReorderLevel = model.ReorderLevel,

                IsFinishedProduct = model.IsFinishedProduct,

                IsActive = true
            };

            _context.RawItems.Add(rawItem);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 2601 || sql.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This raw item already exists.");

                return null;
            }

            return rawItem;
        }
    }
}