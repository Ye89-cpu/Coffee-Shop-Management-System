
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class MenuController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public MenuController(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. MENU LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var query = _context.Menus
                .Include(m => m.Recipe)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(m =>
                    m.Name.Contains(keyword));
            }

            ViewData["Search"] = search;

            var menus = await query
                .OrderBy(m => m.Name)
                .ToListAsync();

            return View(menus);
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
                new MenuFormViewModel());
        }

        // =====================================
        // 3. CREATE - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            MenuFormViewModel model)
        {
            model.MenuId = 0;

            await ValidateMenuAsync(model);

            if (!ModelState.IsValid)
                return View("Form", model);

            var menu = new Menu
            {
                Name = model.Name.Trim(),

                SellingPrice = model.SellingPrice,

                IsAvailable = true
            };

            _context.Menus.Add(menu);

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
                    nameof(model.Name),
                    "This menu already exists.");

                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Menu created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 4. EDIT - GET
        // =====================================

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var menu = await _context.Menus
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MenuId == id);

            if (menu == null)
                return NotFound();

            var model = new MenuFormViewModel
            {
                MenuId = menu.MenuId,
                Name = menu.Name,
                SellingPrice = menu.SellingPrice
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
            MenuFormViewModel model)
        {
            if (id != model.MenuId)
                return BadRequest();

            var menu = await _context.Menus
                .FirstOrDefaultAsync(m => m.MenuId == id);

            if (menu == null)
                return NotFound();

            await ValidateMenuAsync(model, id);

            if (!ModelState.IsValid)
                return View("Form", model);

            menu.Name = model.Name.Trim();

            menu.SellingPrice = model.SellingPrice;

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
                    nameof(model.Name),
                    "This menu already exists.");

                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Menu updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. ENABLE / DISABLE MENU
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(
            int id,
            bool isAvailable)
        {
            var menu = await _context.Menus
                .FirstOrDefaultAsync(m => m.MenuId == id);

            if (menu == null)
                return NotFound();

            menu.IsAvailable = isAvailable;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                isAvailable
                ? "Menu enabled successfully."
                : "Menu disabled successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 7. SERVER-SIDE VALIDATION
        // =====================================

        private async Task ValidateMenuAsync(
            MenuFormViewModel model,
            int? excludeId = null)
        {
            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                string name = model.Name.Trim();

                bool exists = await _context.Menus
                    .AnyAsync(m =>
                        m.Name == name &&
                        (!excludeId.HasValue ||
                         m.MenuId != excludeId.Value));

                if (exists)
                {
                    ModelState.AddModelError(
                        nameof(model.Name),
                        "This menu already exists.");
                }
            }

            if (decimal.Round(model.SellingPrice, 2)
                != model.SellingPrice)
            {
                ModelState.AddModelError(
                    nameof(model.SellingPrice),
                    "Selling price allows only 2 decimal places.");
            }
        }
    }
}
