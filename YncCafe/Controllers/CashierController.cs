
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Cashier")]
    public class CashierController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
