using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductionController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        private readonly ProductionService _productionService;

        private readonly ILogger<ProductionController> _logger;

        private readonly ITimeLimitedDataProtector _protector;

        public ProductionController(
            CoffeeShopBusinessDbContext context,
            ProductionService productionService,
            ILogger<ProductionController> logger,
            IDataProtectionProvider protectionProvider)
        {
            _context = context;

            _productionService = productionService;

            _logger = logger;

            _protector = protectionProvider
                .CreateProtector(
                    "YncCafe.Production.Confirmation.v1")
                .ToTimeLimitedDataProtector();
        }

        // ==========================================
        // 1. Production history
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search)
        {
            var query = _context.ProductionBatches
                .AsNoTracking()
                .Include(b => b.ProductionRecipe)
                .Include(b => b.OutputRawItem)
                .Include(b => b.FinishedProductBatch)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(b =>
                    b.BatchNumber.Contains(search) ||
                    b.ProductionRecipe.Name.Contains(search) ||
                    b.OutputRawItem.Name.Contains(search));
            }

            var batches = await query
                .OrderByDescending(b => b.ProducedAt)
                .ThenByDescending(b => b.ProductionBatchId)
                .ToListAsync();

            ViewData["Search"] = search;

            return View(batches);
        }

        // ==========================================
        // 2. Create production page
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ProductionFormViewModel
            {
                ClientRequestId = Guid.NewGuid(),
                BatchCount = 1
            };

            await PrepareFormAsync(model);

            return View(model);
        }

        // ==========================================
        // 3. Preview production
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Preview(
            ProductionFormViewModel model)
        {
            int? userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Forbid();
            }

            if (model.ClientRequestId == Guid.Empty)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid request. Please reopen the production form.");
            }

            if (model.ExpiryDate.HasValue &&
                model.ExpiryDate.Value <
                    DateOnly.FromDateTime(DateTime.Now))
            {
                ModelState.AddModelError(
                    nameof(model.ExpiryDate),
                    "Expiry date cannot be in the past.");
            }

            if (!ModelState.IsValid)
            {
                await PrepareFormAsync(model);

                return View("Create", model);
            }

            try
            {
                var preview =
                    await _productionService.PreviewAsync(
                        model.ProductionRecipeId!.Value,
                        model.BatchCount!.Value,
                        model.ActualQuantity);

                model.Preview = preview;

                if (!preview.CanProduce)
                {
                    foreach (var error in preview.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error);
                    }
                }
                else
                {
                    // Save approved preview inputs
                    // in a protected confirmation token.

                    var confirmation =
                        new ProductionConfirmationData
                        {
                            ClientRequestId =
                                model.ClientRequestId,

                            ProductionRecipeId =
                                model.ProductionRecipeId.Value,

                            BatchCount =
                                model.BatchCount.Value,

                            ActualQuantity =
                                preview.ActualQuantity,

                            ExpiryDate =
                                model.ExpiryDate!.Value,

                            UserId =
                                userId.Value,

                            Notes =
                                model.Notes
                        };

                    string json =
                        JsonSerializer.Serialize(confirmation);

                    model.ConfirmationToken =
                        _protector.Protect(
                            json,
                            TimeSpan.FromMinutes(15));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Production preview failed for recipe {RecipeId}",
                    model.ProductionRecipeId);

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to calculate production preview.");
            }

            await PrepareFormAsync(model);

            return View("Create", model);
        }

        // ==========================================
        // 4. Confirm production
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(
            string? confirmationToken)
        {
            int? userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(confirmationToken))
            {
                TempData["ErrorMessage"] =
                    "Please preview production before confirming.";

                return RedirectToAction(nameof(Create));
            }

            ProductionConfirmationData? confirmation;

            try
            {
                string json =
                    _protector.Unprotect(confirmationToken);

                confirmation =
                    JsonSerializer.Deserialize
                        <ProductionConfirmationData>(json);
            }
            catch (Exception ex)
                when (ex is CryptographicException ||
                      ex is JsonException ||
                      ex is FormatException)
            {
                TempData["ErrorMessage"] =
                    "Production preview expired or is invalid. " +
                    "Please preview again.";

                return RedirectToAction(nameof(Create));
            }

            if (confirmation == null ||
                confirmation.UserId != userId.Value ||
                confirmation.ClientRequestId == Guid.Empty)
            {
                return Forbid();
            }

            try
            {
                int productionBatchId =
                    await _productionService
                        .ConfirmProductionAsync(
                            confirmation.ProductionRecipeId,
                            confirmation.BatchCount,
                            confirmation.ActualQuantity,
                            confirmation.ExpiryDate,
                            userId.Value,
                            confirmation.ClientRequestId,
                            confirmation.Notes);

                TempData["SuccessMessage"] =
                    "Production completed successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = productionBatchId });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Production validation failed for request {RequestId}",
                    confirmation.ClientRequestId);

                ModelState.AddModelError(
                    string.Empty,
                    "Production could not be completed. " +
                    "Please check stock and preview again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Production confirmation failed for request {RequestId}",
                    confirmation.ClientRequestId);

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to verify production completion. " +
                    "Check production history before retrying.");
            }

            // Preserve the original request ID when retrying.

            var model = new ProductionFormViewModel
            {
                ClientRequestId =
                    confirmation.ClientRequestId,

                ProductionRecipeId =
                    confirmation.ProductionRecipeId,

                BatchCount =
                    confirmation.BatchCount,

                ActualQuantity =
                    confirmation.ActualQuantity,

                ExpiryDate =
                    confirmation.ExpiryDate,

                Notes =
                    confirmation.Notes
            };

            await PrepareFormAsync(model);

            return View("Create", model);
        }

        // ==========================================
        // 5. Production details
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            var batch = await _context.ProductionBatches
                .AsNoTracking()
                .Include(b => b.ProductionRecipe)
                .Include(b => b.OutputRawItem)
                .Include(b => b.FinishedProductBatch)
                .Include(b => b.ProductionBatchItems)
                    .ThenInclude(i => i.RawItem)
                .Include(b => b.ProductionBatchItems)
                    .ThenInclude(i => i.SupplierDeliveryItem)
                .AsSplitQuery()
                .FirstOrDefaultAsync(b =>
                    b.ProductionBatchId == id);

            if (batch == null)
            {
                return NotFound();
            }

            return View(batch);
        }

        // ==========================================
        // 6. Prepare production recipe dropdown
        // ==========================================

        private async Task PrepareFormAsync(
            ProductionFormViewModel model)
        {
            var recipes = await _context.ProductionRecipes
                .AsNoTracking()
                .Where(r =>
                    r.IsActive &&
                    r.OutputRawItem.IsActive &&
                    r.OutputRawItem.IsFinishedProduct &&
                    r.ProductionRecipeItems.Any())
                .OrderBy(r => r.Name)
                .Select(r => new
                {
                    r.ProductionRecipeId,
                    r.Name,
                    r.YieldQuantity,

                    ProductName =
                        r.OutputRawItem.Name,

                    BaseUnit =
                        r.OutputRawItem.BaseUnit
                })
                .ToListAsync();

            model.RecipeOptions = recipes
                .Select(r => new SelectListItem
                {
                    Value =
                        r.ProductionRecipeId.ToString(),

                    Text =
                        $"{r.Name} — " +
                        $"{r.YieldQuantity:0.###} " +
                        $"{r.BaseUnit} per batch"
                })
                .ToList();
        }

        // ==========================================
        // 7. Get authenticated admin user ID
        // ==========================================

        private int? GetCurrentUserId()
        {
            string? value =
                User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(value, out int userId) &&
                userId > 0)
            {
                return userId;
            }

            return null;
        }

        // ==========================================
        // 8. Protected production confirmation data
        // ==========================================

        private sealed class ProductionConfirmationData
        {
            public Guid ClientRequestId { get; set; }

            public int ProductionRecipeId { get; set; }

            public int BatchCount { get; set; }

            public decimal ActualQuantity { get; set; }

            public DateOnly ExpiryDate { get; set; }

            public int UserId { get; set; }

            public string? Notes { get; set; }
        }
    }
}