using Coffee_Shop_Management_System.Models.Purchasing;
using Coffee_Shop_Management_System.Services.Purchasing;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers.Purchasing
{
    public class SuppliersController : Controller
    {
        private readonly SupplierService _supplierService;

        public SuppliersController(SupplierService supplierService)
        {
            _supplierService = supplierService;
        }

        public async Task<IActionResult> Index()
        {
            var suppliers = await _supplierService.GetAllAsync();
            return View(suppliers);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Supplier supplier)
        {
            if (!ModelState.IsValid) return View(supplier);

            await _supplierService.CreateAsync(supplier);
            return RedirectToAction(nameof(Index));
        }
    }
}