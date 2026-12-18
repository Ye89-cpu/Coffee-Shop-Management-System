using Coffee_Shop_Management_System.Models.Purchasing;
using Coffee_Shop_Management_System.Services.Purchasing;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers.Purchasing
{
    public class RawItemsController : Controller
    {
        private readonly RawItemService _rawItemService;

        public RawItemsController(RawItemService rawItemService)
        {
            _rawItemService = rawItemService;
        }

        public async Task<IActionResult> Index()
        {
            var items = await _rawItemService.GetAllAsync();
            return View(items);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RawItem item)
        {
            if (!ModelState.IsValid) return View(item);

            await _rawItemService.CreateAsync(item);
            return RedirectToAction(nameof(Index));
        }
    }
}