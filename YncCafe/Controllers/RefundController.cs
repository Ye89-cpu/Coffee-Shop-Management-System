using System.Security.Claims;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin,Cashier")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RefundController(CoffeeShopBusinessDbContext db, CoffeeShopDbContext accounts,
    RefundService service, ILogger<RefundController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var payments = await db.Payments.AsNoTracking().Include(p => p.Order).ThenInclude(o => o.CafeTable)
            .Include(p => p.Refunds)
            .Where(p => p.Status == "Paid" || p.Status == "PartiallyRefunded" || p.Status == "Refunded")
            .OrderByDescending(p => p.Refunds.Any(r => r.Status == "Pending"))
            .ThenByDescending(p => p.PaymentId).Take(200).ToListAsync();
        return View(payments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var p = await db.Payments.AsNoTracking().Include(x => x.Order).ThenInclude(x => x.CafeTable)
            .SingleOrDefaultAsync(x => x.PaymentId == id);
        if (p == null) return NotFound();
        var refunds = await db.Refunds.AsNoTracking().Where(r => r.PaymentId == id).OrderByDescending(r => r.RefundId).ToListAsync();
        var consumption = await db.InventoryTransactions.AsNoTracking().Include(x => x.RawItem).Include(x => x.SupplierDeliveryItem)
            .Where(x => x.OrderId == p.OrderId && x.TransactionType == "OrderConsumption").ToListAsync();
        var returns = await db.InventoryTransactions.AsNoTracking().Include(x => x.RawItem)
            .Where(x => x.OrderId == p.OrderId && x.TransactionType == "RefundRestock").ToListAsync();
        return View(new RefundPageViewModel { Payment = p, Refunds = refunds, Consumption = consumption, Returns = returns });
    }

    private async Task<int?> StaffAsync(bool adminOnly)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0) return null;
        bool active = await accounts.Users.AnyAsync(u => u.UserId == id && u.IsActive && u.Role.IsActive &&
            (u.Role.RoleName == "Admin" || (!adminOnly && u.Role.RoleName == "Cashier")));
        return active ? id : null;
    }

    private async Task<IActionResult> ExecuteAsync(int paymentId, bool adminOnly, Func<int,Task> operation, string message)
    {
        var staff = await StaffAsync(adminOnly);
        if (!staff.HasValue) return Forbid();
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Invalid input. Check all required fields and numeric values.";
            return RedirectToAction(nameof(Details), new { id = paymentId });
        }
        try { await operation(staff.Value); TempData["SuccessMessage"] = message; }
        catch (InvalidOperationException ex) { TempData["ErrorMessage"] = ex.Message; }
        catch (DbUpdateException ex)
        { logger.LogError(ex, "Refund database update failed"); TempData["ErrorMessage"] = "Save failed. Check the refund record before retrying. Do not return money twice."; }
        catch (SqlException ex)
        { logger.LogError(ex, "Refund SQL failure"); TempData["ErrorMessage"] = "Database error. Check the refund record before retrying. Do not return money twice."; }
        return RedirectToAction(nameof(Details), new { id = paymentId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> RequestRefund(int paymentId, decimal amount, string? reason, Guid requestId) =>
        ExecuteAsync(paymentId, false, id => service.RequestAsync(paymentId, amount, reason, requestId, id), "Refund request saved.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public Task<IActionResult> Review(int paymentId, int refundId, bool approve, string? note) =>
        ExecuteAsync(paymentId, true, id => service.ReviewAsync(refundId, approve, note, id), "Review saved.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Claim(int paymentId, int refundId) =>
        ExecuteAsync(paymentId, false, id => service.ClaimAsync(refundId, id), "Payout assigned. Check whether money was already returned before proceeding.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int paymentId, int refundId, string? reference, bool verified) =>
        ExecuteAsync(paymentId, false, id => service.CompleteAsync(refundId, reference, verified, id), "Refund completed. Do not return money again.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public Task<IActionResult> Restock(int paymentId, int refundId, int sourceId, decimal quantity, bool verified, string? note) =>
        ExecuteAsync(paymentId, true, id => service.RestockAsync(refundId, sourceId, quantity, verified, note, id), "Verified stock return saved.");

    [HttpGet]
    public async Task<IActionResult> Receipt(int id)
    {
        var r = await db.Refunds.AsNoTracking().Include(x => x.Payment).ThenInclude(x => x.Order)
            .SingleOrDefaultAsync(x => x.RefundId == id && x.Status == "Completed");
        if (r == null) return NotFound();
        var ids = new int?[] { r.RequestedByUserId, r.ReviewedByUserId, r.ProcessedByUserId }.Where(x => x.HasValue).Select(x => x!.Value).ToArray();
        ViewData["StaffNames"] = await accounts.Users.AsNoTracking().Where(u => ids.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId,u => u.FullName);
        return View(r);
    }
}
