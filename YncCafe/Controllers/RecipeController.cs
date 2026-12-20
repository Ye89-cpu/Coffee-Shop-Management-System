using System.Data;

using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RecipeController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly UnitConversionService _unitService;

        private readonly ILogger<RecipeController> _logger;

        private const int MaxIngredients = 50;

        public RecipeController(
            CoffeeShopBusinessDbContext context,
            UnitConversionService unitService,
            ILogger<RecipeController> logger)
        {
            _context = context;
            _unitService = unitService;
            _logger = logger;
        }

        // =====================================
        // 1. CREATE OR EDIT RECIPE - GET
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Edit(int menuId)
        {
            var menu = await _context.Menus
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.MenuId == menuId);

            if (menu == null)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeItems)
                .ThenInclude(i => i.RawItem)
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.MenuId == menuId);

            if (recipe != null &&
                (recipe.YieldQuantity != 1m ||
                 recipe.RecipeItems.Count > MaxIngredients))
            {
                return BadRequest(
                    "This recipe exceeds the current editor limits.");
            }

            var model = new RecipeFormViewModel
            {
                MenuId = menuId,

                Name = recipe?.Name ??
                    menu.Name + " Recipe"
            };

            if (recipe != null)
            {
                model.Ingredients = recipe.RecipeItems
                    .OrderBy(i => i.RecipeItemId)
                    .Select(i =>
                        new RecipeIngredientInputViewModel
                        {
                            RawItemId = i.RawItemId,

                            UnitConversionId =
                                i.UnitConversionId,

                            Quantity = i.Quantity
                        })
                    .ToList();

                // Calculate estimated ingredient cost
                try
                {
                    decimal totalCost = 0m;

                    foreach (var item in recipe.RecipeItems)
                    {
                        decimal baseQuantity =
                            await _unitService.ConvertToBaseAsync(
                                item.RawItemId,
                                item.UnitConversionId,
                                item.Quantity);

                        totalCost +=
                            baseQuantity * item.RawItem.UnitCost;
                    }

                    ViewData["EstimatedCost"] = totalCost;

                    ViewData["EstimatedMargin"] =
                        menu.SellingPrice - totalCost;
                }
                catch (InvalidOperationException ex)
                {
                    ViewData["CostError"] = ex.Message;
                }
                catch (OverflowException)
                {
                    ViewData["CostError"] =
                        "Ingredient cost exceeds supported limits.";
                }
            }

            await PrepareFormAsync(model, menu);

            return View(model);
        }

        // =====================================
        // 2. CREATE OR EDIT RECIPE - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int menuId,
            RecipeFormViewModel model)
        {
            if (menuId != model.MenuId)
                return BadRequest();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var menu = await _context.Menus
                .FirstOrDefaultAsync(m =>
                    m.MenuId == menuId);

            if (menu == null)
                return NotFound();

            var recipe = await _context.Recipes
                .Include(r => r.RecipeItems)
                .FirstOrDefaultAsync(r =>
                    r.MenuId == menuId);

            if (recipe != null &&
                (recipe.YieldQuantity != 1m ||
                 recipe.RecipeItems.Count > MaxIngredients))
            {
                return BadRequest(
                    "This recipe exceeds the current editor limits.");
            }

            model.Ingredients ??= new();

            if (model.Ingredients.Count > MaxIngredients)
                return BadRequest("Too many ingredient rows.");

            // Ignore completely empty rows
            var inputs = model.Ingredients
                .Where(i =>
                    i.RawItemId.HasValue ||
                    i.UnitConversionId.HasValue ||
                    i.Quantity.HasValue)
                .ToList();

            if (inputs.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Add at least one ingredient.");
            }

            var usedRawItems = new HashSet<int>();

            // Validate ingredients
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

                if (!usedRawItems.Add(rawItemId))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "The same raw item cannot appear twice.");
                }

                try
                {
                    // Verify conversion and stock precision
                    await _unitService.ConvertToBaseAsync(
                        rawItemId,
                        input.UnitConversionId,
                        input.Quantity.Value);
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

            if (!ModelState.IsValid)
            {
                await PrepareFormAsync(model, menu);

                return View(model);
            }

            // Create recipe if it does not exist
            if (recipe == null)
            {
                recipe = new Recipe
                {
                    MenuId = menuId,

                    Name = model.Name.Trim(),

                    YieldQuantity = 1m
                };

                _context.Recipes.Add(recipe);
            }
            else
            {
                recipe.Name = model.Name.Trim();
            }

            // Find ingredients removed from the form
            var removedItems = recipe.RecipeItems
                .Where(i =>
                    !usedRawItems.Contains(i.RawItemId))
                .ToList();

            _context.RecipeItems.RemoveRange(removedItems);

            // Add or update ingredients
            foreach (var input in inputs)
            {
                int rawItemId = input.RawItemId!.Value;

                var existingItem = recipe.RecipeItems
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
                    recipe.RecipeItems.Add(
                        new RecipeItem
                        {
                            RawItemId = rawItemId,

                            Quantity = input.Quantity!.Value,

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
            {
                _logger.LogError(
                    ex,
                    "Unable to save recipe for menu {MenuId}",
                    menuId);

                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "Unable to save recipe. Please try again.";

                return RedirectToAction(
                    nameof(Edit),
                    new { menuId });
            }

            TempData["SuccessMessage"] =
                "Recipe saved successfully. Review your selling price.";

            return RedirectToAction(
                "Review",
                "Menu",
                new { id = menuId });
        }

        // =====================================
        // 3. PREPARE FORM AND DROPDOWNS
        // =====================================

        private async Task PrepareFormAsync(
            RecipeFormViewModel model,
            Menu menu)
        {
            ViewBag.RawItemTypes = await _context.RawItemTypes
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .ToListAsync();
            ViewData["MenuName"] = menu.Name;

            ViewData["SellingPrice"] = menu.SellingPrice;

            var rawItems = await _context.RawItems
                .AsNoTracking()
                .Where(r => r.IsActive)
                .OrderBy(r => r.Name)
                .ToListAsync();

            ViewBag.RawItemOptions = rawItems
                .Select(r => new SelectListItem
                {
                    Value = r.RawItemId.ToString(),

                    Text = r.Name + " (" +
                        r.BaseUnit + ")"
                })
                .ToList();

            var conversions = await _context.UnitConversions
                .Include(c => c.RawItem)
                .AsNoTracking()
                .Where(c => c.RawItem.IsActive)
                .OrderBy(c => c.RawItem.Name)
                .ThenBy(c => c.FromUnit)
                .ToListAsync();

            ViewBag.ConversionOptions = conversions
                .Select(c => new SelectListItem
                {
                    Value = c.UnitConversionId.ToString(),

                    Text = c.RawItem.Name + ": " +
                        c.FromUnit + " → " + c.ToUnit
                })
                .ToList();
            ViewBag.ConversionItems = conversions;

            // Prepare empty ingredient rows
            ViewBag.MaxIngredients = MaxIngredients;

            if (model.Ingredients.Count == 0)
            {
                model.Ingredients.Add(
                    new RecipeIngredientInputViewModel());
            }
        }
    }
}