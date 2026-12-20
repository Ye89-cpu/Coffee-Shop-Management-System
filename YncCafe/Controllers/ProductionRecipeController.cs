using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin")]
public class ProductionRecipeController : Controller
{
    private readonly CoffeeShopBusinessDbContext _context;

    private readonly UnitConversionService _unitService;

    private const int MaxIngredients = 50;

    public ProductionRecipeController(
        CoffeeShopBusinessDbContext context,
        UnitConversionService unitService)
    {
        _context = context;
        _unitService = unitService;
    }

    // =====================================
    // 1. PRODUCTION RECIPE LIST
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search)
    {
        var query = _context.ProductionRecipes
            .Include(r => r.OutputRawItem)
            .Include(r => r.ProductionRecipeItems)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string keyword = search.Trim();

            query = query.Where(r =>
                r.Name.Contains(keyword) ||
                r.OutputRawItem.Name.Contains(keyword));
        }

        ViewData["Search"] = search;

        var recipes = await query
            .OrderBy(r => r.Name)
            .ToListAsync();

        return View(recipes);
    }

    // =====================================
    // 2. CREATE - GET
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ProductionRecipeFormViewModel
        {
            YieldQuantity = 1
        };

        await PrepareFormAsync(model);

        return View("Form", model);
    }

    // =====================================
    // 3. CREATE - POST
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ProductionRecipeFormViewModel model)
    {
        model.ProductionRecipeId = 0;

        return await SaveRecipeAsync(model, null);
    }

    // =====================================
    // 4. EDIT - GET
    // =====================================

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var recipe = await _context.ProductionRecipes
            .Include(r => r.ProductionRecipeItems)
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.ProductionRecipeId == id);

        if (recipe == null)
            return NotFound();

        var model = new ProductionRecipeFormViewModel
        {
            ProductionRecipeId =
                recipe.ProductionRecipeId,

            Name = recipe.Name,

            OutputRawItemId =
                recipe.OutputRawItemId,

            YieldQuantity =
                recipe.YieldQuantity,

            Description =
                recipe.Description,

            Ingredients = recipe.ProductionRecipeItems
                .OrderBy(i => i.ProductionRecipeItemId)
                .Select(i =>
                    new ProductionIngredientInputViewModel
                    {
                        RawItemId = i.RawItemId,

                        UnitConversionId =
                            i.UnitConversionId,

                        Quantity = i.Quantity
                    })
                .ToList()
        };

        await PrepareFormAsync(model);

        return View("Form", model);
    }

    // =====================================
    // 5. EDIT - POST
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ProductionRecipeFormViewModel model)
    {
        if (id != model.ProductionRecipeId)
            return BadRequest();

        return await SaveRecipeAsync(model, id);
    }

    // =====================================
    // 6. SAVE RECIPE
    // =====================================

    private async Task<IActionResult> SaveRecipeAsync(
        ProductionRecipeFormViewModel model,
        int? id)
    {
        model.Ingredients ??= new();

        if (model.Ingredients.Count > MaxIngredients)
            return BadRequest("Too many ingredients.");

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        ProductionRecipe? recipe = null;

        if (id.HasValue)
        {
            recipe = await _context.ProductionRecipes
                .Include(r => r.ProductionRecipeItems)
                .FirstOrDefaultAsync(r =>
                    r.ProductionRecipeId == id.Value);

            if (recipe == null)
                return NotFound();
        }

        // Ignore completely empty rows
        var inputs = model.Ingredients
            .Where(i =>
                i.RawItemId.HasValue ||
                i.UnitConversionId.HasValue ||
                i.Quantity.HasValue)
            .ToList();

        await ValidateRecipeAsync(model, inputs, id);

        if (!ModelState.IsValid)
        {
            await transaction.RollbackAsync();

            await PrepareFormAsync(model);

            return View("Form", model);
        }

        // Create new recipe
        if (recipe == null)
        {
            recipe = new ProductionRecipe
            {
                IsActive = true
            };

            _context.ProductionRecipes.Add(recipe);
        }

        // Update recipe information
        recipe.Name = model.Name.Trim();

        recipe.OutputRawItemId =
            model.OutputRawItemId!.Value;

        recipe.YieldQuantity =
            model.YieldQuantity!.Value;

        recipe.Description =
            string.IsNullOrWhiteSpace(model.Description)
                ? null
                : model.Description.Trim();

        // Find selected raw item IDs
        var selectedIds = inputs
            .Select(i => i.RawItemId!.Value)
            .ToHashSet();

        // Remove deleted ingredients
        var removedItems = recipe.ProductionRecipeItems
            .Where(i => !selectedIds.Contains(i.RawItemId))
            .ToList();

        _context.ProductionRecipeItems
            .RemoveRange(removedItems);

        // Add or update ingredients
        foreach (var input in inputs)
        {
            int rawItemId = input.RawItemId!.Value;

            var existingItem = recipe.ProductionRecipeItems
                .FirstOrDefault(i =>
                    i.RawItemId == rawItemId);

            if (existingItem != null)
            {
                existingItem.Quantity =
                    input.Quantity!.Value;

                existingItem.UnitConversionId =
                    input.UnitConversionId;
            }
            else
            {
                recipe.ProductionRecipeItems.Add(
                    new ProductionRecipeItem
                    {
                        RawItemId = rawItemId,

                        Quantity =
                            input.Quantity!.Value,

                        UnitConversionId =
                            input.UnitConversionId
                    });
            }
        }

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  (sql.Number == 2601 ||
                   sql.Number == 2627))
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "Duplicate recipe name or ingredient.");

            await PrepareFormAsync(model);

            return View("Form", model);
        }

        TempData["SuccessMessage"] =
            "Production recipe saved successfully.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================
    // 7. SERVER-SIDE VALIDATION
    // =====================================

    private async Task ValidateRecipeAsync(
        ProductionRecipeFormViewModel model,
        List<ProductionIngredientInputViewModel> inputs,
        int? excludeId)
    {
        // Check duplicate recipe name
        if (!string.IsNullOrWhiteSpace(model.Name))
        {
            string name = model.Name.Trim();

            bool exists = await _context.ProductionRecipes
                .AnyAsync(r =>
                    r.Name == name &&
                    (!excludeId.HasValue ||
                     r.ProductionRecipeId != excludeId.Value));

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This production recipe already exists.");
            }
        }

        // Validate output product
        var output = await _context.RawItems
            .AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.RawItemId == model.OutputRawItemId &&
                r.IsFinishedProduct &&
                r.IsActive);

        if (output == null)
        {
            ModelState.AddModelError(
                nameof(model.OutputRawItemId),
                "Select an active finished product.");
        }

        // Validate production yield
        if (model.YieldQuantity.HasValue)
        {
            decimal yield = model.YieldQuantity.Value;

            if (decimal.Round(yield, 3) != yield)
            {
                ModelState.AddModelError(
                    nameof(model.YieldQuantity),
                    "Yield allows only 3 decimal places.");
            }

            if (output?.BaseUnit == "pcs" &&
                decimal.Truncate(yield) != yield)
            {
                ModelState.AddModelError(
                    nameof(model.YieldQuantity),
                    "Pieces must be a whole number.");
            }
        }

        // Require at least one ingredient
        if (inputs.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Add at least one ingredient.");

            return;
        }

        var usedRawItems = new HashSet<int>();

        foreach (var input in inputs)
        {
            if (!input.RawItemId.HasValue ||
                input.RawItemId.Value <= 0 ||
                !input.Quantity.HasValue ||
                input.Quantity.Value <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Every ingredient requires a raw item " +
                    "and a positive quantity.");

                continue;
            }

            int rawItemId = input.RawItemId.Value;

            // Prevent self-reference
            if (rawItemId == model.OutputRawItemId)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Output product cannot be its own ingredient.");

                continue;
            }

            // Prevent duplicate ingredients
            if (!usedRawItems.Add(rawItemId))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Duplicate ingredients are not allowed.");

                continue;
            }

            // Validate ingredient type
            var rawItem = await _context.RawItems
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == rawItemId &&
                    r.IsActive &&
                    !r.IsFinishedProduct);

            if (rawItem == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Select an active raw material.");

                continue;
            }

            // Validate unit conversion
            try
            {
                decimal baseQuantity =
                    await _unitService.ConvertToBaseAsync(
                        rawItemId,
                        input.UnitConversionId,
                        input.Quantity.Value);

                if (rawItem.BaseUnit == "pcs" &&
                    decimal.Truncate(baseQuantity)
                        != baseQuantity)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"{rawItem.Name} requires whole pieces.");
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message);
            }
            catch (OverflowException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Converted quantity is too large.");
            }
        }
    }

    // =====================================
    // 8. ENABLE / DISABLE RECIPE
    // =====================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(
        int id,
        bool isActive)
    {
        var recipe = await _context.ProductionRecipes
            .FirstOrDefaultAsync(r =>
                r.ProductionRecipeId == id);

        if (recipe == null)
            return NotFound();

        recipe.IsActive = isActive;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            isActive
            ? "Production recipe enabled."
            : "Production recipe disabled.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================
    // 9. PREPARE FORM DROPDOWNS
    // =====================================

    private async Task PrepareFormAsync(
        ProductionRecipeFormViewModel model)
    {
        // Finished product dropdown
        var outputs = await _context.RawItems
            .AsNoTracking()
            .Where(r =>
                r.IsActive &&
                r.IsFinishedProduct)
            .OrderBy(r => r.Name)
            .ToListAsync();

        ViewBag.OutputOptions = outputs
            .Select(r => new SelectListItem
            {
                Value = r.RawItemId.ToString(),

                Text = $"{r.Name} ({r.BaseUnit})"
            })
            .ToList();

        // Raw material dropdown
        var rawItems = await _context.RawItems
            .AsNoTracking()
            .Where(r =>
                r.IsActive &&
                !r.IsFinishedProduct)
            .OrderBy(r => r.Name)
            .ToListAsync();

        ViewBag.RawItemOptions = rawItems
            .Select(r => new SelectListItem
            {
                Value = r.RawItemId.ToString(),

                Text = $"{r.Name} ({r.BaseUnit})"
            })
            .ToList();

        // Unit conversions
        var conversions = await _context.UnitConversions
            .Include(c => c.RawItem)
            .AsNoTracking()
            .Where(c =>
                c.RawItem.IsActive &&
                !c.RawItem.IsFinishedProduct)
            .OrderBy(c => c.RawItem.Name)
            .ThenBy(c => c.FromUnit)
            .ToListAsync();

        ViewBag.ConversionItems = conversions;

        ViewBag.ConversionOptions = conversions
            .Select(c => new SelectListItem
            {
                Value = c.UnitConversionId.ToString(),

                Text = $"{c.FromUnit} → {c.ToUnit}"
            })
            .ToList();

        ViewBag.MaxIngredients = MaxIngredients;

        if (model.Ingredients.Count == 0)
        {
            model.Ingredients.Add(
                new ProductionIngredientInputViewModel());
        }

        // ==========================================
        // Production cost preview data
        // ==========================================

        var costItems = await _context.RawItems
            .AsNoTracking()
            .Where(r => r.IsActive)
            .Select(r => new
            {
                r.RawItemId,
                r.BaseUnit,
                r.UnitCost,
                r.IsFinishedProduct
            })
            .ToListAsync();

        ViewBag.ProductionCostItems = costItems
            .Select(r => new
            {
                id = r.RawItemId,
                baseUnit = r.BaseUnit,

                unitCost = r.UnitCost.ToString(
                    "0.00",
                    System.Globalization.CultureInfo.InvariantCulture
                ),

                isFinishedProduct = r.IsFinishedProduct
            })
            .ToList();

        var costConversions = await _context.UnitConversions
            .AsNoTracking()
            .Where(c =>
                c.RawItem.IsActive &&
                !c.RawItem.IsFinishedProduct)
            .Select(c => new
            {
                c.UnitConversionId,
                c.RawItemId,
                c.FromUnit,
                c.ToUnit,
                c.Factor
            })
            .ToListAsync();

        ViewBag.ProductionCostConversions = costConversions
            .Select(c => new
            {
                id = c.UnitConversionId,
                rawItemId = c.RawItemId,
                fromUnit = c.FromUnit,
                toUnit = c.ToUnit,

                factor = c.Factor.ToString(
                    "0.######",
                    System.Globalization.CultureInfo.InvariantCulture
                ),

                error = UnitConversionService.ValidateConversion(
                    c.FromUnit,
                    c.ToUnit,
                    c.Factor
                )
            })
            .ToList();
    }
}