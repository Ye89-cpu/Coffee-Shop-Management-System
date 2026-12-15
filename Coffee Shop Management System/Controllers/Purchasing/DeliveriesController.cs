using Coffee_Shop_Management_System.Contracts.Purchasing;
using Coffee_Shop_Management_System.Services.Purchasing;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers.Purchasing
{
    public class DeliveriesController : Controller
    {
        private readonly SupplierDeliveryService _deliveryService;

        public DeliveriesController(SupplierDeliveryService deliveryService)
        {
            _deliveryService = deliveryService;
        }

        public async Task<IActionResult> Index()
        {
            var deliveries = await _deliveryService.GetAllAsync();
            return View(deliveries);
        }

        public IActionResult Receive() => View(new ReceiveDeliveryRequest());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receive(ReceiveDeliveryRequest request)
        {
            if (!ModelState.IsValid || !request.Lines.Any())
                return View(request);

            await _deliveryService.ReceiveDeliveryAsync(request);
            return RedirectToAction(nameof(Index));
        }
    }
}