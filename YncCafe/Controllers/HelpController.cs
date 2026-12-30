using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopTestDb.Controllers;

[AllowAnonymous]
public sealed class HelpController : Controller
{
    [HttpGet("/Help")]
    [HttpGet("/Help/{topic}")]
    public IActionResult Index(string? topic)
    {
        var key = topic?.ToLowerInvariant() ?? "faq";
        if (key is not ("faq" or "ordering" or "rewards" or "privacy" or "cookies" or "terms"))
            return NotFound();
        ViewData["Title"] = "Help & Legal";
        return View("Index", key);
    }
}
