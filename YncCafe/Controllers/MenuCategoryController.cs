using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin")]
public class MenuCategoryController : Controller
{
    private readonly CoffeeShopBusinessDbContext _context;

    public MenuCategoryController(
        CoffeeShopBusinessDbContext context)
    {
        _context = context;
    }

    // =====================================
    // 1. CATEGORY LIST
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _context.MenuCategories
            .Include(c => c.Menus)
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(categories);
    }

    // =====================================
    // 2. CREATE - GET
    // =====================================

    [HttpGet]
    public IActionResult Create()
    {
        return View("Form",
            new MenuCategoryFormViewModel());
    }

    // =====================================
    // 3. CREATE - POST
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        MenuCategoryFormViewModel model)
    {
        model.MenuCategoryId = 0;

        await ValidateCategoryAsync(model);

        if (!ModelState.IsValid)
            return View("Form", model);

        var category = new MenuCategory
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim()
        };

        _context.MenuCategories.Add(category);

        return await SaveAsync(model);
    }

    // =====================================
    // 4. EDIT - GET
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.MenuCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.MenuCategoryId == id);

        if (category == null)
            return NotFound();

        var model = new MenuCategoryFormViewModel
        {
            MenuCategoryId = category.MenuCategoryId,
            Name = category.Name,
            Description = category.Description
        };

        return View("Form", model);
    }

    // =====================================
    // 5. EDIT - POST
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        MenuCategoryFormViewModel model)
    {
        if (id != model.MenuCategoryId)
            return BadRequest();

        var category = await _context.MenuCategories
            .FindAsync(id);

        if (category == null)
            return NotFound();

        await ValidateCategoryAsync(model);

        if (!ModelState.IsValid)
            return View("Form", model);

        category.Name = model.Name.Trim();
        category.Description = model.Description?.Trim();

        return await SaveAsync(model);
    }

    // =====================================
    // 6. VALIDATION
    // =====================================

    private async Task ValidateCategoryAsync(
        MenuCategoryFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "Category name is required.");

            return;
        }

        string name = model.Name.Trim();

        bool exists = await _context.MenuCategories
            .AnyAsync(c =>
                c.Name == name &&
                c.MenuCategoryId != model.MenuCategoryId);

        if (exists)
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "This category already exists.");
        }
    }

    // =====================================
    // 7. SAVE CHANGES
    // =====================================

    private async Task<IActionResult> SaveAsync(
        MenuCategoryFormViewModel model)
    {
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
                "This category already exists.");

            return View("Form", model);
        }

        TempData["SuccessMessage"] =
            "Category saved successfully.";

        return RedirectToAction(nameof(Index));
    }
}