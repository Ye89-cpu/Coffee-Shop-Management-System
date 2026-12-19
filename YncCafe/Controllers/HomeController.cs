using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CoffeeShopTestDb.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly MenuAvailabilityService
            _availabilityService;

        public HomeController(
            MenuAvailabilityService availabilityService)
        {
            _availabilityService = availabilityService;
        }

        // HOME PAGE

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // CUSTOMER MENU

        [HttpGet("/PublicMenu")]
        public async Task<IActionResult> PublicMenu(
            string? search)
        {
            var availability =
                await _availabilityService.EvaluateAsync(
                    Array.Empty<MenuOrderLineInput>());

            var menus = availability.Menus
                .Where(m =>
                    m.Status == "Available" ||
                    m.Status == "Out of Stock")
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                menus = menus.Where(m =>
                    m.Name.Contains(
                        search.Trim(),
                        StringComparison.OrdinalIgnoreCase));
            }

            ViewData["Search"] = search;

            return View(menus.ToList());
        }

        // ABOUT US

        [HttpGet("/About")]
        public IActionResult About()
        {
            return View();
        }

        // CONTACT US

        [HttpGet("/Contact")]
        public IActionResult Contact()
        {
            return View();
        }

        // PRIVACY

        public IActionResult Privacy()
        {
            return View();
        }

        // ERROR

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}