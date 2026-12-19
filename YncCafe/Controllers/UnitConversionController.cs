
using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class UnitConversionController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly UnitConversionService _service;

        public UnitConversionController(
            CoffeeShopBusinessDbContext context,
            UnitConversionService service)
        {
            _context = context;
            _service = service;
        }

        // =====================================
        // 1. CONVERSION LIST AND PREVIEW
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? conversionId,
            decimal? quantity)
        {
            var query = _context.UnitConversions
                .Include(c => c.RawItem)
                .Include(c => c.RecipeItems)
                .AsNoTracking()
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                query = query.Where(c =>
                    c.RawItem.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(c =>
                    c.RawItem.Name.Contains(keyword) ||
                    c.FromUnit.Contains(keyword) ||
                    c.ToUnit.Contains(keyword));
            }

            ViewData["Search"] = search;

            var conversions = await query
                .OrderBy(c => c.RawItem.Name)
                .ThenBy(c => c.FromUnit)
                .ToListAsync();

            // Optional conversion calculator
            if (conversionId.HasValue)
            {
                var conversion = conversions
                    .FirstOrDefault(c =>
                        c.UnitConversionId ==
                            conversionId.Value);

                if (conversion == null)
                    return NotFound();

                if (!quantity.HasValue ||
                    !ModelState.IsValid)
                {
                    ViewData["TestError"] =
                        "Enter a valid quantity.";
                }
                else
                {
                    try
                    {
                        decimal result =
                            await _service.ConvertToBaseAsync(
                                conversion.RawItemId,
                                conversion.UnitConversionId,
                                quantity.Value);

                        ViewData["TestResult"] =
                            $"{quantity.Value:0.###} " +
                            $"{conversion.FromUnit} = " +
                            $"{result:0.###} " +
                            $"{conversion.ToUnit}";
                    }
                    catch (InvalidOperationException ex)
                    {
                        ViewData["TestError"] = ex.Message;
                    }
                }
            }

            return View(conversions);
        }

        // =====================================
        // 2. CREATE - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadRawItemsAsync();

            return View(
                "Form",
                new UnitConversionFormViewModel());
        }

        // =====================================
        // 3. CREATE - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            UnitConversionFormViewModel model)
        {
            var rawItem = await _context.RawItems
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == model.RawItemId &&
                    r.IsActive);

            if (rawItem == null)
            {
                ModelState.AddModelError(
                    nameof(model.RawItemId),
                    "Select an active raw item.");
            }

            string fromUnit =
                UnitConversionService.NormalizeUnit(
                    model.FromUnit ?? string.Empty);

            if (rawItem != null)
            {
                string? error =
                    UnitConversionService.ValidateConversion(
                        fromUnit,
                        rawItem.BaseUnit,
                        model.Factor);

                if (error != null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error);
                }

                bool exists = await _context.UnitConversions
                    .AnyAsync(c =>
                        c.RawItemId == model.RawItemId &&
                        c.FromUnit == fromUnit &&
                        c.ToUnit == rawItem.BaseUnit);

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.FromUnit),
                        "This conversion already exists.");
                }
            }

            if (!ModelState.IsValid || rawItem == null)
            {
                await LoadRawItemsAsync(model.RawItemId);

                return View("Form", model);
            }

            var conversion = new UnitConversion
            {
                RawItemId = rawItem.RawItemId,

                FromUnit = fromUnit,

                ToUnit = rawItem.BaseUnit,

                Factor = model.Factor
            };

            _context.UnitConversions.Add(conversion);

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
                    "This conversion already exists.");

                await LoadRawItemsAsync(model.RawItemId);

                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Unit conversion created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 4. EDIT - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var conversion = await _context.UnitConversions
                .Include(c => c.RawItem)
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.UnitConversionId == id);

            if (conversion == null)
                return NotFound();

            bool inUse = await _context.RecipeItems
                .AnyAsync(r =>
                    r.UnitConversionId == id);

            if (inUse)
            {
                TempData["ErrorMessage"] =
                    "This conversion is used by a recipe.";

                return RedirectToAction(nameof(Index));
            }

            ViewData["RawItemName"] =
                conversion.RawItem.Name;

            ViewData["ToUnit"] =
                conversion.ToUnit;

            var model = new UnitConversionFormViewModel
            {
                UnitConversionId =
                    conversion.UnitConversionId,

                RawItemId = conversion.RawItemId,

                FromUnit = conversion.FromUnit,

                Factor = conversion.Factor
            };

            return View("Form", model);
        }

        // =====================================
        // 5. EDIT - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            UnitConversionFormViewModel model)
        {
            if (id != model.UnitConversionId)
                return BadRequest();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var conversion = await _context.UnitConversions
                .Include(c => c.RawItem)
                .FirstOrDefaultAsync(c =>
                    c.UnitConversionId == id);

            if (conversion == null)
                return NotFound();

            // Never change the raw item or units
            if (conversion.RawItemId != model.RawItemId ||
                conversion.FromUnit != model.FromUnit)
            {
                return BadRequest();
            }

            bool inUse = await _context.RecipeItems
                .AnyAsync(r =>
                    r.UnitConversionId == id);

            if (inUse)
            {
                TempData["ErrorMessage"] =
                    "Cannot edit a conversion used by a recipe.";

                return RedirectToAction(nameof(Index));
            }

            ViewData["RawItemName"] =
                conversion.RawItem.Name;

            ViewData["ToUnit"] =
                conversion.ToUnit;

            if (!conversion.RawItem.IsActive ||
                conversion.ToUnit != conversion.RawItem.BaseUnit)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Raw item is inactive or base unit has changed.");
            }

            string? error =
                UnitConversionService.ValidateConversion(
                    conversion.FromUnit,
                    conversion.ToUnit,
                    model.Factor);

            if (error != null)
            {
                ModelState.AddModelError(
                    nameof(model.Factor),
                    error);
            }

            if (!ModelState.IsValid)
                return View("Form", model);

            // Only factor can be updated
            conversion.Factor = model.Factor;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Unit conversion updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. LOAD RAW ITEM DROPDOWN
        // =====================================

        private async Task LoadRawItemsAsync(
            int? selectedId = null)
        {
            var rawItems = await _context.RawItems
                .AsNoTracking()
                .Where(r => r.IsActive)
                .OrderBy(r => r.Name)
                .ToListAsync();

            ViewBag.RawItemOptions = new SelectList(
                rawItems.Select(r => new
                {
                    r.RawItemId,

                    DisplayName =
                        r.Name + " (" + r.BaseUnit + ")"
                }),
                "RawItemId",
                "DisplayName",
                selectedId);
        }
    }
}
