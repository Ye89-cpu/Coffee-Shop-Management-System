using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin,Cashier")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class MenuAvailabilityController : Controller
    {
        private readonly MenuAvailabilityService _service;

        public MenuAvailabilityController(
            MenuAvailabilityService service)
        {
            _service = service;
        }

        // =====================================
        // MENU STOCK AVAILABILITY PAGE
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _service.PreviewAsync(
                Array.Empty<MenuOrderLineInput>());

            return View(model);
        }

        // =====================================
        // REAL-TIME QUANTITY VALIDATION
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Check(
            [FromForm] MenuAvailabilityRequest request)
        {
            if (!ModelState.IsValid || request.Lines == null || request.Lines.Any(l => l == null))
            {
                return BadRequest(new
                {
                    message = "Invalid order quantity."
                });
            }

            var result = await _service.PreviewAsync(
                request.Lines);

            return Json(result);
        }
    }
}
