using Coffee_Shop_Management_System.Services;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers
{
    public class ReportsController : Controller
    {
        private readonly ReportsService _reportsService;

        public ReportsController(ReportsService reportsService)
        {
            _reportsService = reportsService;
        }

        public IActionResult Index()
        {
            var stockReport = _reportsService.GetStockReport();

            return View(stockReport);
        }

        public IActionResult StockMovements()
        {
            var movements = _reportsService.GetStockMovementReport();

            return View(movements);
        }

        public IActionResult StockMovementsByDate(
            DateTime startDate,
            DateTime endDate)
        {
            var movements = _reportsService.GetStockMovementReport(
                startDate,
                endDate);

            return View(movements);
        }
    }
}
