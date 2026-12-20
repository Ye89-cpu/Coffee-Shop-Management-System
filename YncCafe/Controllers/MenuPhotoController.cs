using CoffeeShopTestDb.Data.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MenuPhotoController(CoffeeShopBusinessDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Show(int id, CancellationToken ct)
    {
        var admin = Request.IsHttps && User.IsInRole("Admin");
        var bytes = await db.MenuPhotos.AsNoTracking()
            .Where(p => p.MenuId == id && (admin || (p.Menu.IsAvailable && p.Menu.SellingPrice > 0)))
            .Select(p => p.Jpeg).SingleOrDefaultAsync(ct);
        if (bytes == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(bytes, "image/jpeg");
    }
}
