
using System.Security.Claims;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RawItemTypeController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public RawItemTypeController(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. CATEGORY LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.RawItemTypes
                .Include(t => t.RawItems)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(t =>
                    t.Name.Contains(keyword));
            }

            ViewData["Search"] = search;

            var types = await query
                .OrderBy(t => t.Name)
                .ToListAsync();

            return View(types);
        }

        // =====================================
        // 2. CREATE - GET
        // =====================================

        [HttpGet]
        public IActionResult Create()
        {
            return View(new RawItemTypeFormViewModel());
        }

        // =====================================
        // 3. CREATE - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            RawItemTypeFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string name = model.Name.Trim();

            bool exists = await _context.RawItemTypes
                .AnyAsync(t => t.Name == name);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This category already exists.");

                return View(model);
            }

            // Get current Admin UserId
            string? userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId)
                || userId <= 0)
            {
                return Forbid();
            }

            var rawItemType = new RawItemType
            {
                Name = name,

                Description =
                    string.IsNullOrWhiteSpace(model.Description)
                    ? null
                    : model.Description.Trim(),

                CreatedByUserId = userId
            };

            _context.RawItemTypes.Add(rawItemType);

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
                    "This category already exists.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Category created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 4. EDIT - GET
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var type = await _context.RawItemTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.RawItemTypeId == id);

            if (type == null)
                return NotFound();

            var model = new RawItemTypeFormViewModel
            {
                RawItemTypeId = type.RawItemTypeId,
                Name = type.Name,
                Description = type.Description
            };

            return View(model);
        }

        // =====================================
        // 5. EDIT - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            RawItemTypeFormViewModel model)
        {
            if (id != model.RawItemTypeId)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var type = await _context.RawItemTypes
                .FirstOrDefaultAsync(t =>
                    t.RawItemTypeId == id);

            if (type == null)
                return NotFound();

            string name = model.Name.Trim();

            bool exists = await _context.RawItemTypes
                .AnyAsync(t =>
                    t.Name == name &&
                    t.RawItemTypeId != id);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This category already exists.");

                return View(model);
            }

            type.Name = name;

            type.Description =
                string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();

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
                    "This category already exists.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Category updated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
