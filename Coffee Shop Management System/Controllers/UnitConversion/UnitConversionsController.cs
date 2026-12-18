using Coffee_Shop_Management_System.Features.UnitConversion.Contracts;
using Coffee_Shop_Management_System.Services.UnitConversion;
using Microsoft.AspNetCore.Mvc;

namespace Coffee_Shop_Management_System.Controllers.UnitConversion
{
    public class UnitConversionsController : Controller
    {
        private readonly IUnitConversionService _unitConversionService;

        public UnitConversionsController(IUnitConversionService unitConversionService)
        {
            _unitConversionService = unitConversionService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var conversions = await _unitConversionService.GetAllAsync();
            var rawItems = await _unitConversionService.GetRawItemsAsync();

            ViewBag.RawItems = rawItems;
            return View("~/Views/UnitConversion/Index.cshtml", conversions);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var conversion = await _unitConversionService.GetByIdAsync(id);
            if (conversion == null)
            {
                return NotFound();
            }

            return View("~/Views/UnitConversion/Details.cshtml", conversion);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateRawItemsAsync();
            return View("~/Views/UnitConversion/Create.cshtml", new UnitConversionRequest());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UnitConversionRequest request)
        {
            if (!ModelState.IsValid)
            {
                await PopulateRawItemsAsync();
                return View("~/Views/UnitConversion/Create.cshtml", request);
            }

            var result = await _unitConversionService.CreateAsync(request);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                await PopulateRawItemsAsync();
                return View("~/Views/UnitConversion/Create.cshtml", request);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var conversion = await _unitConversionService.GetByIdAsync(id);
            if (conversion == null)
            {
                return NotFound();
            }

            await PopulateRawItemsAsync();
            return View("~/Views/UnitConversion/Edit.cshtml", new UnitConversionRequest
            {
                RawItemId = conversion.RawItemId,
                FromUnit = conversion.FromUnit,
                ToUnit = conversion.ToUnit,
                Factor = conversion.Factor
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UnitConversionRequest request)
        {
            if (!ModelState.IsValid)
            {
                await PopulateRawItemsAsync();
                return View("~/Views/UnitConversion/Edit.cshtml", request);
            }

            var result = await _unitConversionService.UpdateAsync(id, request);
            if (!result.Success)
            {
                if (result.ErrorMessage.Contains("not found", StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                await PopulateRawItemsAsync();
                return View("~/Views/UnitConversion/Edit.cshtml", request);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var conversion = await _unitConversionService.GetByIdAsync(id);
            if (conversion == null)
            {
                return NotFound();
            }

            return View("~/Views/UnitConversion/Delete.cshtml", conversion);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!await _unitConversionService.DeleteAsync(id))
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Convert(ConversionRequest request)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(x => x.Errors)
                    .Select(x => x.ErrorMessage)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToList();

                return Json(ConversionResult.Failed(
                    errors.Count > 0 ? string.Join(" ", errors) : "Invalid conversion request."));
            }

            var result = await _unitConversionService.ConvertAsync(request);
            return Json(result);
        }

        private async Task PopulateRawItemsAsync()
        {
            ViewBag.RawItems = await _unitConversionService.GetRawItemsAsync();
        }
    }
}
