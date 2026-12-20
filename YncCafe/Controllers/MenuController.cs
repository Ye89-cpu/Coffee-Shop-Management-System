using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class MenuController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly MenuPublishValidationService _publishing;

        public MenuController(
            CoffeeShopBusinessDbContext context,
            MenuPublishValidationService publishing)
        {
            _context = context;
            _publishing = publishing;
        }

        // =====================================
        // 1. MENU LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var query = _context.Menus
                .Include(m => m.LinkedRawItem)
                .Include(m => m.Recipe)
                .Include(m => m.MenuCategory)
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
        public async Task<IActionResult> Create()
        {
            var model = new MenuFormViewModel
            {
                MenuType = MenuTypes.MadeToOrder,

                SellingPrice = 0m
            };

            await PrepareMenuFormAsync(model);

            return View("Form", model);
        }

        // =====================================
        // 3. CREATE - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6291456)]
        public async Task<IActionResult> Create(
            MenuFormViewModel model)
        {
            model.MenuId = 0;

            await ValidateMenuAsync(model);
            await ValidateMenuStockAsync(model);

            if (model.MenuCategoryId.HasValue)
            {
                bool categoryExists =
                    await _context.MenuCategories.AnyAsync(c =>
                        c.MenuCategoryId ==
                            model.MenuCategoryId.Value);

                if (!categoryExists)
                {
                    ModelState.AddModelError(
                        nameof(model.MenuCategoryId),
                        "Invalid menu category.");
                }
            }

            var jpeg = await ReadPhotoAsync(model);
            if (!ModelState.IsValid)
            {
                await PrepareMenuFormAsync(model);
                return View("Form", model);
            }

            var menu = new Menu
            {
                Name = model.Name.Trim(),

                SellingPrice = model.SellingPrice,

                MenuCategoryId = model.MenuCategoryId,

                Description =
                    NormalizeDescription(model.Description),

                MenuType = model.MenuType,

                LinkedRawItemId = model.LinkedRawItemId,

                QuantityPerSale = model.QuantityPerSale,

                // Newly created menus start as drafts
                IsAvailable = false
            };

            _context.Menus.Add(menu);
            if (jpeg != null)
                _context.MenuPhotos.Add(new MenuPhoto { Menu = menu, Jpeg = jpeg });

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

                await PrepareMenuFormAsync(model);
                return View("Form", model);
            }

            if (MenuTypes.RequiresRecipe(menu.MenuType))
            {
                TempData["SuccessMessage"] =
                    "Menu draft saved. Please configure ingredients.";

                return RedirectToAction(
                    "Edit",
                    "Recipe",
                    new { menuId = menu.MenuId });
            }

            TempData["SuccessMessage"] =
                "Product menu draft saved successfully.";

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
            {
                return NotFound();
            }

            var model = new MenuFormViewModel
            {
                MenuId = menu.MenuId,

                Name = menu.Name,

                MenuCategoryId = menu.MenuCategoryId,

                Description = menu.Description,
                HasPhoto = await _context.MenuPhotos.AnyAsync(p => p.MenuId == id),

                SellingPrice = menu.SellingPrice,

                MenuType = menu.MenuType,

                LinkedRawItemId = menu.LinkedRawItemId,

                QuantityPerSale = menu.QuantityPerSale
            };

            await PrepareMenuFormAsync(model);

            return View("Form", model);
        }

        // =====================================
        // 5. EDIT - POST
        // =====================================

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6291456)]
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
            await ValidateMenuStockAsync(model, menu);

            if (menu.IsAvailable && menu.SellingPrice != model.SellingPrice)
            {
                ModelState.AddModelError(
                    nameof(model.SellingPrice),
                    "Use Review & Publish to change a published price.");
            }

            model.HasPhoto = await _context.MenuPhotos.AnyAsync(p => p.MenuId == id);
            var jpeg = await ReadPhotoAsync(model);
            if (!ModelState.IsValid)
            {
                await PrepareMenuFormAsync(model);
                return View("Form", model);
            }

            bool stockConfigurationChanged =
                menu.MenuType != model.MenuType ||
                menu.LinkedRawItemId != model.LinkedRawItemId ||
                menu.QuantityPerSale != model.QuantityPerSale;

            menu.Name = model.Name.Trim();

            menu.SellingPrice = model.SellingPrice;

            menu.MenuCategoryId = model.MenuCategoryId;

            menu.Description =
                NormalizeDescription(model.Description);

            menu.MenuType = model.MenuType;

            menu.LinkedRawItemId = model.LinkedRawItemId;

            menu.QuantityPerSale = model.QuantityPerSale;

            if (model.RemovePhoto || jpeg != null)
            {
                var photo = await _context.MenuPhotos.FindAsync(id);
                if (model.RemovePhoto && photo != null) _context.MenuPhotos.Remove(photo);
                else if (jpeg != null)
                {
                    if (photo == null) _context.MenuPhotos.Add(new MenuPhoto { Menu = menu, Jpeg = jpeg });
                    else photo.Jpeg = jpeg;
                }
            }

            // Require review after stock configuration changes
            if (stockConfigurationChanged)
            {
                menu.IsAvailable = false;
            }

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

                await PrepareMenuFormAsync(model);
                return View("Form", model);
            }

            TempData["SuccessMessage"] =
                "Menu updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 6. The only direct status change is disabling a menu.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, bool? isAvailable)
        {
            if (!ModelState.IsValid || id <= 0 || !isAvailable.HasValue) return BadRequest();
            if (isAvailable.Value) return RedirectToAction(nameof(Review), new { id });

            var menu = await _context.Menus.SingleOrDefaultAsync(m => m.MenuId == id);
            if (menu == null) return NotFound();
            menu.IsAvailable = false;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Menu disabled.";
            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Menu> ReviewQuery() => _context.Menus
            .Include(m => m.MenuCategory)
            .Include(m => m.LinkedRawItem)
            .Include(m => m.Recipe).ThenInclude(r => r!.RecipeItems)
            .AsSingleQuery();

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Review(int id)
        {
            var menu = await ReviewQuery().AsNoTracking().SingleOrDefaultAsync(m => m.MenuId == id);
            if (menu == null) return NotFound();
            return View(await _publishing.CheckAsync(menu, menu.SellingPrice));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(
            MenuPublishViewModel input, bool acknowledgeWarnings = false,
            string? reviewedCost = null, string? reviewedPrice = null)
        {
            if (input.MenuId <= 0) return BadRequest();

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);
            var menu = await ReviewQuery().SingleOrDefaultAsync(m => m.MenuId == input.MenuId);
            if (menu == null) return NotFound();

            var review = await _publishing.CheckAsync(menu, input.SellingPrice);
            if (!review.HasValidPrice)
                ModelState.AddModelError(nameof(input.SellingPrice),
                    "Enter a positive selling price with up to two decimal places.");

            if (review.HasWarnings && (!acknowledgeWarnings ||
                reviewedCost != review.CostKey || reviewedPrice != review.PriceKey))
                ModelState.AddModelError("", "Review the current price and warnings, then confirm again.");

            if (!review.CanPublish || !ModelState.IsValid)
            {
                await transaction.RollbackAsync();
                return View("Review", review);
            }

            menu.SellingPrice = input.SellingPrice;
            menu.IsAvailable = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = "Menu published successfully.";
            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // 9. SERVER-SIDE VALIDATION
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

        // ==========================================
        // Validate menu stock configuration
        // ==========================================

        private async Task ValidateMenuStockAsync(
            MenuFormViewModel model,
            Menu? existingMenu = null)
        {
            if (!MenuTypes.IsValid(model.MenuType))
            {
                ModelState.AddModelError(
                    nameof(model.MenuType),
                    "Invalid menu type.");

                return;
            }

            if (existingMenu != null &&
                existingMenu.MenuType == MenuTypes.MadeToOrder &&
                model.MenuType != MenuTypes.MadeToOrder)
            {
                bool hasRecipe = await _context.Recipes
                    .AnyAsync(r =>
                        r.MenuId == existingMenu.MenuId);

                if (hasRecipe)
                {
                    ModelState.AddModelError(
                        nameof(model.MenuType),
                        "This menu already has a recipe. " +
                        "Create a separate linked-product menu " +
                        "to preserve the existing recipe.");

                    return;
                }
            }

            if (MenuTypes.RequiresRecipe(model.MenuType))
            {
                model.LinkedRawItemId = null;

                model.QuantityPerSale = null;

                ModelState.Remove(
                    nameof(model.LinkedRawItemId));

                ModelState.Remove(
                    nameof(model.QuantityPerSale));

                return;
            }

            if (!model.LinkedRawItemId.HasValue ||
                model.LinkedRawItemId.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.LinkedRawItemId),
                    "Please select an inventory item.");

                return;
            }

            var rawItem = await _context.RawItems
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.RawItemId == model.LinkedRawItemId.Value);

            if (rawItem == null)
            {
                ModelState.AddModelError(
                    nameof(model.LinkedRawItemId),
                    "Inventory item not found.");

                return;
            }

            if (!rawItem.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.LinkedRawItemId),
                    "Selected inventory item is inactive.");

                return;
            }

            if (!rawItem.IsFinishedProduct)
            {
                ModelState.AddModelError(
                    nameof(model.LinkedRawItemId),
                    "Select a finished or purchased product.");

                return;
            }

            if (!model.QuantityPerSale.HasValue ||
                model.QuantityPerSale.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.QuantityPerSale),
                    "Quantity per sale must be greater than zero.");

                return;
            }

            decimal quantity = model.QuantityPerSale.Value;

            if (quantity > 999999999999999.999m ||
                decimal.Round(quantity, 3) != quantity)
            {
                ModelState.AddModelError(
                    nameof(model.QuantityPerSale),
                    "Quantity allows up to 3 decimal places.");

                return;
            }

            if (string.Equals(
                    rawItem.BaseUnit,
                    "pcs",
                    StringComparison.OrdinalIgnoreCase)
                && quantity % 1m != 0)
            {
                ModelState.AddModelError(
                    nameof(model.QuantityPerSale),
                    "Pieces must be whole numbers.");
            }
        }

        // ==========================================
        // Prepare menu stock dropdowns
        // ==========================================

        private async Task PrepareMenuFormAsync(
            MenuFormViewModel model)
        {
            await LoadCategoriesAsync(model.MenuCategoryId);

            model.MenuTypeOptions = new List<SelectListItem>
            {
                new SelectListItem
                {
                    Value = MenuTypes.MadeToOrder,
                    Text = "Made to Order"
                },
                new SelectListItem
                {
                    Value = MenuTypes.FinishedProduct,
                    Text = "Finished Product"
                },
                new SelectListItem
                {
                    Value = MenuTypes.PurchasedProduct,
                    Text = "Purchased Product"
                }
            };

            var items = await _context.RawItems
                .AsNoTracking()
                .Where(r =>
                    r.IsActive &&
                    r.IsFinishedProduct)
                .OrderBy(r => r.Name)
                .Select(r => new
                {
                    r.RawItemId,
                    r.Name,
                    r.BaseUnit,

                    PhysicalStock =
                        r.Inventory == null
                            ? 0m
                            : r.Inventory.QuantityOnHand
                })
                .ToListAsync();

            model.LinkedItemOptions = items
                .Select(r => new SelectListItem
                {
                    Value = r.RawItemId.ToString(),

                    Text =
                        $"{r.Name} ({r.BaseUnit}) — " +
                        $"Physical Stock: {r.PhysicalStock:0.###}"
                })
                .ToList();
        }

        private async Task LoadCategoriesAsync(
            int? selectedCategoryId)
        {
            var categories = await _context.MenuCategories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.MenuCategories = new SelectList(
                categories,
                "MenuCategoryId",
                "Name",
                selectedCategoryId);
        }

        private async Task<byte[]?> ReadPhotoAsync(MenuFormViewModel model)
        {
            if (model.Photo == null) return null;
            if (model.RemovePhoto)
                ModelState.AddModelError(nameof(model.Photo), "Choose either replace or remove.");
            if (!ModelState.IsValid) return null;
            try
            {
                return await MenuImage.ConvertAsync(model.Photo, HttpContext.RequestAborted);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException
                or NotSupportedException or ArgumentException or OverflowException)
            {
                ModelState.AddModelError(nameof(model.Photo),
                    "Select a valid JPEG or PNG up to 5 MiB, 6000 pixels per side and 16 megapixels.");
                return null;
            }
        }

        private static string? NormalizeDescription(
            string? description)
        {
            return string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CostReview(
            int id, [FromServices] MenuCostService menuCostService)
        {
            if (id <= 0) return BadRequest();
            var model = await menuCostService.CalculateAsync(id);
            if (model == null) return NotFound();
            return View(model);
        }
    }
}
