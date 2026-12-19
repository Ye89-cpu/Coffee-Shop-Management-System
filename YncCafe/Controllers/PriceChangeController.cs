
using System.Data;
using System.Security.Claims;

using CoffeeShopTestDb.Data.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PriceChangeController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _context;

        public PriceChangeController(
            CoffeeShopBusinessDbContext context)
        {
            _context = context;
        }

        // =====================================
        // PRICE CHANGE LIST
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string status = "Pending")
        {
            string[] allowedStatuses =
            {
                "All",
                "Pending",
                "Approved",
                "Rejected"
            };

            if (!allowedStatuses.Contains(status))
                return BadRequest();

            var query = _context.PriceChanges
                .Include(p => p.RawItem)
                .Include(p => p.Supplier)
                .AsNoTracking()
                .AsQueryable();

            if (status != "All")
            {
                query = query.Where(p =>
                    p.Status == status);
            }

            ViewData["Status"] = status;

            var records = await query
                .OrderByDescending(p => p.RecordedAt)
                .ThenByDescending(p => p.PriceChangeId)
                .Take(200)
                .ToListAsync();

            return View(records);
        }

        // =====================================
        // APPROVE PRICE CHANGE
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            string? userIdValue =
                User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId)
                || userId <= 0)
            {
                return Forbid();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var change = await _context.PriceChanges
                .Include(p => p.RawItem)
                .FirstOrDefaultAsync(p =>
                    p.PriceChangeId == id);

            if (change == null)
                return NotFound();

            // Prevent duplicate approval
            if (change.Status != "Pending")
            {
                TempData["ErrorMessage"] =
                    "This price change has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent outdated price approval
            if (change.RawItem.UnitCost
                != change.OldUnitCost)
            {
                TempData["ErrorMessage"] =
                    "The master cost has changed. " +
                    "Reject this outdated request and review the latest cost.";

                return RedirectToAction(nameof(Index));
            }

            if (!change.RawItem.IsActive)
            {
                TempData["ErrorMessage"] =
                    "Cannot update an inactive raw item.";

                return RedirectToAction(nameof(Index));
            }

            // Update approved master cost
            change.RawItem.UnitCost =
                change.NewUnitCost;

            change.Status = "Approved";

            change.ReviewedByUserId = userId;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Price change approved. Master cost updated.";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // REJECT PRICE CHANGE
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            string? userIdValue =
                User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out int userId)
                || userId <= 0)
            {
                return Forbid();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var change = await _context.PriceChanges
                .FirstOrDefaultAsync(p =>
                    p.PriceChangeId == id);

            if (change == null)
                return NotFound();

            if (change.Status != "Pending")
            {
                TempData["ErrorMessage"] =
                    "This request has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            change.Status = "Rejected";

            change.ReviewedByUserId = userId;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Price change rejected. Master cost unchanged.";

            return RedirectToAction(nameof(Index));
        }
    }
}
