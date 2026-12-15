using Coffee_Shop_Management_System.Services;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers
{
    public class PriceChangesController : Controller
    {
        private readonly PriceChangeService _priceChangeService;

        public PriceChangesController(PriceChangeService priceChangeService)
        {
            _priceChangeService = priceChangeService;
        }

        public IActionResult Index()
        {
            var priceChanges = _priceChangeService.GetAll();

            return View(priceChanges);
        }
    }
}
