using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;
using CoffeeShopTestDb.ViewModels.Customer;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

using System.Diagnostics;
using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly MenuAvailabilityService
            _availabilityService;

        private readonly CoffeeShopDbContext _context;

        private readonly ILogger<HomeController> _logger;

        public HomeController(
            MenuAvailabilityService availabilityService,
            CoffeeShopDbContext context,
            ILogger<HomeController> logger)
        {
            _availabilityService = availabilityService;

            _context = context;

            _logger = logger;
        }

        // =====================================
        // 1. HOMEPAGE
        // =====================================

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public IActionResult Index()
        {
            return View();
        }

        // =====================================
        // 2. CUSTOMER MENU
        // =====================================

        [HttpGet("/PublicMenu")]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PublicMenu(
            string? search,
            [FromServices] CoffeeShopBusinessDbContext db)
        {
            var availability =
                await _availabilityService.EvaluateAsync(
                    Array.Empty<MenuOrderLineInput>());

            ViewData["Search"] = search;

            return View(
                await MenuCatalog.CardsAsync(
                    db,
                    availability));
        }

        // =====================================
        // 3. ABOUT US
        // =====================================

        [HttpGet("/About")]
        public IActionResult About()
        {
            return View();
        }

        // =====================================
        // 4. CURRENT CUSTOMER
        // =====================================

        private async Task<User?> GetCustomerAsync()
        {
            var auth =
                await HttpContext.AuthenticateAsync(
                    "CustomerScheme");

            if (!auth.Succeeded ||
                auth.Principal == null ||
                !auth.Principal.IsInRole("Customer"))
            {
                return null;
            }

            var id = auth.Principal.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int userId))
            {
                return null;
            }

            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Customer");
        }

        // =====================================
        // 5. CONTACT US PAGE
        // =====================================

        [HttpGet("/Contact")]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Contact()
        {
            var customer = await GetCustomerAsync();

            var model = new ContactFormViewModel();

            if (customer != null)
            {
                model.FullName = customer.FullName;

                model.Email = customer.Email;
            }

            ViewData["IsCustomer"] = customer != null;

            return View(
                "~/Views/Home/Contact.cshtml",
                model);
        }

        // =====================================
        // 6. SEND CONTACT MESSAGE
        // =====================================

        [HttpPost("/Contact/Send")]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("CustomerAuthLimit")]
        [RequestSizeLimit(64 * 1024)]
        public async Task<IActionResult> SendContact(
            ContactFormViewModel model)
        {
            if (!Request.IsHttps)
            {
                return BadRequest(
                    "Please use HTTPS to send a message.");
            }

            var customer = await GetCustomerAsync();

            ViewData["IsCustomer"] = customer != null;

            // Use authenticated account information

            if (customer != null)
            {
                model.FullName = customer.FullName;

                model.Email = customer.Email;

                ModelState.Remove(
                    nameof(model.FullName));

                ModelState.Remove(
                    nameof(model.Email));
            }

            // Category validation

            if (!ContactFormViewModel.Categories
                .Contains(model.Category))
            {
                ModelState.AddModelError(
                    nameof(model.Category),
                    "Please select a valid category.");
            }

            if (string.IsNullOrWhiteSpace(model.FullName) ||
                model.FullName.Trim().Length < 2)
            {
                ModelState.AddModelError(
                    nameof(model.FullName),
                    "Please enter your full name.");
            }

            if (string.IsNullOrWhiteSpace(model.Subject) ||
                model.Subject.Trim().Length < 3)
            {
                ModelState.AddModelError(
                    nameof(model.Subject),
                    "Please enter a valid subject.");
            }

            if (string.IsNullOrWhiteSpace(model.Message) ||
                model.Message.Trim().Length < 10)
            {
                ModelState.AddModelError(
                    nameof(model.Message),
                    "Message must contain at least 10 characters.");
            }

            if (!ModelState.IsValid)
            {
                return View(
                    "~/Views/Home/Contact.cshtml",
                    model);
            }

            // Create message

            var message = new ContactMessage
            {
                CustomerUserId = customer?.UserId,

                FullName = model.FullName.Trim(),

                Email = model.Email.Trim()
                    .ToLowerInvariant(),

                PhoneNumber =
                    string.IsNullOrWhiteSpace(
                        model.PhoneNumber)
                    ? null
                    : model.PhoneNumber.Trim(),

                Subject = model.Subject.Trim(),

                Category = model.Category,

                Message = model.Message.Trim(),

                Status = "Unread",

                CreatedAt = DateTime.Now
            };

            try
            {
                _context.ContactMessages.Add(message);

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Contact message save failed.");

                ModelState.AddModelError(
                    "",
                    "Unable to send your message. Please try again.");

                return View(
                    "~/Views/Home/Contact.cshtml",
                    model);
            }

            TempData["ContactSuccess"] =
                $"Thank you! Your message has been received. " +
                $"Reference #MSG-{message.ContactMessageId:D5}";

            return RedirectToAction(nameof(Contact));
        }

        // =====================================
        // 7. PRIVACY
        // =====================================

        public IActionResult Privacy()
        {
            return View();
        }

        // =====================================
        // 8. ERROR
        // =====================================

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