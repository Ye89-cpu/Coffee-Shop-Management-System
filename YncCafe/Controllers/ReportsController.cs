using CoffeeShopTestDb.Services.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopTestDb.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(ReportsService reports) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, CancellationToken ct, bool excel = false)
    {
        if (!ModelState.IsValid) return BadRequest("Invalid date.");
        var today = DateTime.Today;
        var start = (from ?? today.AddDays(-6)).Date;
        var finish = (to ?? today).Date;
        if (start > finish || finish > today || (finish - start).Days > 365)
            return BadRequest("Choose a valid date range of up to 366 days, ending no later than today.");
        var report=await reports.GetAsync(start,finish,ct);
        if (excel) return File(ReportWorkbook.Export(report),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"YNC-{start:yyyyMMdd}-{finish:yyyyMMdd}.xlsx");
        return View(report);
    }
}
