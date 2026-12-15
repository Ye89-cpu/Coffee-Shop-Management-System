using Coffee_Shop_Management_System.Features.Inventory.Contracts;
using Coffee_Shop_Management_System.Services;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers
{
    public class InventoryController : Controller
    {
        private readonly InventoryService _inventoryService;

        public InventoryController(InventoryService inventoryService)
        {
            _inventoryService = inventoryService;
        }
        
        public IActionResult Index()
        {
            var inventories = _inventoryService.GetAll();

            return View(inventories);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult StockIn(StockMovementRequest request)
        {
            if (!ModelState.IsValid || request.Quantity <= 0)
            {
                return BadRequest(ModelState);
            }

            bool result = _inventoryService.StockIn(request);

            if (!result)
            {
                return BadRequest("Stock In failed.");
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult StockOut(StockMovementRequest request)
        {
            if (!ModelState.IsValid || request.Quantity <= 0)
            {
                return BadRequest(ModelState);
            }

            bool result = _inventoryService.StockOut(request);

            if (!result)
            {
                return BadRequest("Stock Out failed.");
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
