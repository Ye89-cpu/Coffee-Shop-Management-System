using System.Security.Claims;
using Microsoft.Data.SqlClient;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Mvc.Rendering;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    public class InventoryController : Controller
    {
        private readonly InventoryService _inventoryService;

        private readonly CoffeeShopBusinessDbContext _context;

        private readonly CoffeeShopDbContext _authContext;

        public InventoryController(
            InventoryService inventoryService,
            CoffeeShopBusinessDbContext context,
            CoffeeShopDbContext authContext)
        {
            _inventoryService = inventoryService;
            _context = context;
            _authContext = authContext;
        }

        // =====================================
        // INVENTORY DASHBOARD
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model =
                await _inventoryService.GetDashboardAsync();

            return View(model);
        }

        // =====================================
        // INVENTORY TRANSACTION HISTORY
        // =====================================

        [HttpGet]
        public async Task<IActionResult> History(
            string? search,
            string? type, DateTime? fromDate, DateTime? toDate, string? period, int pageNumber=1)
        {
            var today = DateTime.Today;
            if (period is "today" or "yesterday" or "week" or "month")
            {
                toDate = period == "yesterday" ? today.AddDays(-1) : today;
                fromDate = period switch { "week"=>today.AddDays(-6), "month"=>today.AddDays(1-today.Day), _=>toDate };
            }
            if (!ModelState.IsValid || fromDate > toDate || toDate?.Date == DateTime.MaxValue.Date)
                return BadRequest("Check the dates and filter values.");
            ViewData["StartDay"] = fromDate?.ToString("yyyy-MM-dd");
            ViewData["EndDay"] = toDate?.ToString("yyyy-MM-dd");
            ViewData["Term"] = search;
            ViewData["Kind"] = type;
            var model = new InventoryHistoryViewModel
            {
                Search = search,
                Type = type
            };

            var query = _context.InventoryTransactions
                .Include(t => t.RawItem)
                .Include(t => t.SupplierDeliveryItem)
                .Include(t => t.ProductionBatch)
                .Include(t => t.FinishedProductBatch)
                    .ThenInclude(f => f!.ProductionBatch)
                .AsNoTracking()
                .AsQueryable();

            // Search by raw item or batch number
            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim();

                query = query.Where(t =>
                    t.RawItem.Name.Contains(keyword) ||
                    (t.ProductionBatch != null && t.ProductionBatch.BatchNumber.Contains(keyword)) ||
                    (t.FinishedProductBatch != null &&
                     t.FinishedProductBatch.ProductionBatch.BatchNumber.Contains(keyword)) ||
                    (t.SupplierDeliveryItem != null &&
                     t.SupplierDeliveryItem.BatchNumber != null &&
                     t.SupplierDeliveryItem.BatchNumber
                        .Contains(keyword)));
            }

            // Filter by transaction type
            if (!string.IsNullOrWhiteSpace(type))
            {
                if (!model.TransactionTypes.Contains(type))
                    return BadRequest();

                query = query.Where(t =>
                    t.TransactionType == type);
            }

            if (fromDate.HasValue) query=query.Where(t=>t.CreatedAt>=fromDate.Value.Date);
            if (toDate.HasValue) query=query.Where(t=>t.CreatedAt<toDate.Value.Date.AddDays(1));
            var count = await query.CountAsync();
            int pages = Math.Max(1,(count+9)/10);
            pageNumber = Math.Clamp(pageNumber,1,pages);
            ViewData["PageInfo"] = (pageNumber,pages,count);
            model.Transactions = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t =>
                    t.InventoryTransactionId)
                .Skip((pageNumber-1)*10).Take(10)
                .ToListAsync();

            // Get staff IDs
            var userIds = model.Transactions
                .Where(t => t.UserId.HasValue)
                .Select(t => t.UserId!.Value)
                .Distinct()
                .ToList();

            // Read staff names from custom Users table
            if (userIds.Count > 0)
            {
                model.StaffNames = await _authContext.Users
                    .AsNoTracking()
                    .Where(u => userIds.Contains(u.UserId))
                    .ToDictionaryAsync(
                        u => u.UserId,
                        u => u.FullName
                    );
            }

            return View(model);
        }

        // =====================================
        // EXPIRY MONITORING
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Expiry(
            string status = "all")
        {
            var dashboard =
                await _inventoryService.GetDashboardAsync();

            var batches = dashboard.Batches.AsEnumerable();

            batches = status switch
            {
                "soon" => batches.Where(b =>
                    b.DaysRemaining.HasValue &&
                    b.DaysRemaining.Value >= 0 &&
                    b.DaysRemaining.Value <= 7),

                "expired" => batches.Where(b =>
                    b.ExpiryStatus == "Expired"),

                "undated" => batches.Where(b =>
                    !b.ExpiryDate.HasValue),

                _ => batches
            };

            ViewData["Status"] = status;

            return View(batches.ToList());
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisposeExpired(
            int? batchId, int? finishedBatchId, decimal expectedRemaining,
            string? reason)
        {
            if (!ModelState.IsValid || batchId.HasValue == finishedBatchId.HasValue ||
                (batchId ?? finishedBatchId) <= 0 || expectedRemaining <= 0)
                return BadRequest("Reload the expiry page and select one batch.");
            string? userIdValue =
                User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId)
                || userId <= 0)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(reason)
                || reason.Trim().Length > 300)
            {
                TempData["ErrorMessage"] =
                    "Please enter a valid disposal reason.";

                return RedirectToAction(nameof(Expiry));
            }

            try
            {
                await _inventoryService.DisposeExpiredBatchAsync(
                    batchId, finishedBatchId, expectedRemaining,
                    userId,
                    reason
                );

                TempData["SuccessMessage"] =
                    "Expired stock disposal recorded successfully.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    "Unable to save disposal. No stock changes were committed.";
            }
            catch (SqlException ex) when (ex.Number == 1205)
            {
                TempData["ErrorMessage"] =
                    "Inventory is busy. Refresh and try again.";
            }

            return RedirectToAction(nameof(Expiry));
        }

        [HttpGet]
        public async Task<IActionResult> Fefo(
            int? rawItemId,
            decimal? quantity,
            [FromServices] FefoStockService fefoService)
        {
            var model = new FefoPreviewViewModel
            {
                RawItemId = rawItemId,

                Quantity = quantity,

                RawItemOptions = await _context.RawItems
                    .AsNoTracking()
                    .Where(r => r.IsActive)
                    .OrderBy(r => r.Name)
                    .Select(r => new SelectListItem
                    {
                        Value = r.RawItemId.ToString(),

                        Text = r.Name + " (" + r.BaseUnit + ")"
                    })
                    .ToListAsync()
            };

            if (!ModelState.IsValid)
                return View(model);

            if (rawItemId.HasValue || quantity.HasValue)
            {
                if (!rawItemId.HasValue ||
                    !quantity.HasValue ||
                    rawItemId.Value <= 0 ||
                    quantity.Value <= 0)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Select a raw item and enter a valid quantity.");

                    return View(model);
                }

                model.Result = await fefoService.AllocateAsync(
                    rawItemId.Value,
                    quantity.Value
                );
            }

            return View(model);
        }


    }
}
