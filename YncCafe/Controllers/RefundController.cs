using System.Security.Claims;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Services;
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
    public async Task<IActionResult> Index(DateTime? from, DateTime? to,
        int pageNumber = 1, string? filter = null, int? number = null)
    {
        if (!ModelState.IsValid || !PaymentList.Valid(from,to,User.IsInRole("Admin") && filter=="Completed" ? null : filter,number))
            return BadRequest("Check the date range, record number and filter.");
        if (User.IsInRole("Admin"))
        {
            var people = await accounts.Users.AsNoTracking().Where(u=>u.Role.RoleName=="Cashier")
                .ToDictionaryAsync(u=>u.UserId,u=>u.FullName);
            var ids = people.Keys.ToArray();
            var requests = db.Refunds.AsNoTracking().Where(r => r.RequestedByUserId.HasValue &&
                ids.Contains(r.RequestedByUserId.Value));
            if (from.HasValue) requests=requests.Where(r=>r.RequestedAt>=from.Value.Date);
            if (to.HasValue) requests=requests.Where(r=>r.RequestedAt<to.Value.Date.AddDays(1));
            if (number.HasValue) requests=requests.Where(r=>r.PaymentId==number || r.Payment.OrderId==number);
            requests = filter switch {
                "Claimed" => requests.Where(r=>r.Status=="Approved" && r.PayoutStartedByUserId!=null),
                "Approved" => requests.Where(r=>r.Status=="Approved" && r.PayoutStartedByUserId==null),
                "Pending" or "Rejected" or "Completed" => requests.Where(r=>r.Status==filter),
                null => requests,
                _ => requests.Where(r=>r.Payment.Status==filter)
            };
            var count = await requests.CountAsync();
            int pages=Math.Max(1,(count+9)/10);
            int current=Math.Clamp(pageNumber,1,pages);
            var rows=await requests.Include(r=>r.Payment).OrderByDescending(r=>r.Status=="Pending")
                .ThenByDescending(r=>r.RequestedAt).ThenByDescending(r=>r.RefundId)
                .Skip((current-1)*10).Take(10).ToListAsync();
            return View("Queue", new RefundQueue(rows,people,from,to,filter,number,current,pages,count));
        }
        return View(await PaymentList.LoadAsync(db,from,to,pageNumber,filter,number,true));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var p = await db.Payments.AsNoTracking().Include(x => x.Order).ThenInclude(x => x.CafeTable)
            .Include(x => x.Order).ThenInclude(x => x.OrderItems).ThenInclude(i => i.Menu)
            .AsSplitQuery()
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

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Cashier")]
    public Task<IActionResult> RequestRefund(int paymentId, string? scope, int? orderItemId,
        string? reason, Guid requestId) =>
        ExecuteAsync(paymentId, false,
            id => service.RequestAsync(paymentId, scope, orderItemId, reason, requestId, id),
            "Refund request submitted to Admin for approval.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public Task<IActionResult> Review(int paymentId, int refundId, [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] bool approve, string? note) =>
        ExecuteAsync(paymentId, true, id => service.ReviewAsync(paymentId, refundId, approve, note, id), "Review saved.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Claim(int paymentId, int refundId) =>
        ExecuteAsync(paymentId, false, id => service.ClaimAsync(paymentId, refundId, id), "Payout assigned. Check whether money was already returned before proceeding.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int paymentId, int refundId, string? reference, bool verified) =>
        ExecuteAsync(paymentId, false, id => service.CompleteAsync(paymentId, refundId, reference, verified, id), "Refund completed. Do not return money again.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public Task<IActionResult> Restock(int paymentId, int refundId, int sourceId, decimal quantity, bool verified, string? note) =>
        ExecuteAsync(paymentId, true, id => service.RestockAsync(paymentId, refundId, sourceId, quantity, verified, note, id), "Verified stock return saved.");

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

public sealed record RefundQueue(List<CoffeeShopTestDb.Models.Business.Refund> Rows,
    Dictionary<int,string> People, DateTime? From, DateTime? To, string? Filter, int? Number,
    int Current, int Pages, int Count);
