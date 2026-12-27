using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.ViewModels.Customer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ContactAdminController : Controller
    {
        private readonly CoffeeShopDbContext _context;

        public ContactAdminController(
            CoffeeShopDbContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. MESSAGE INBOX
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? status,
            string? category,
            int page = 1)
        {
            const int pageSize = 15;

            var query = _context.ContactMessages
                .AsNoTracking();

            var model = new ContactInboxViewModel
            {
                TotalMessages = await query.CountAsync(),

                UnreadMessages = await query
                    .CountAsync(x => x.Status == "Unread"),

                ReadMessages = await query
                    .CountAsync(x => x.Status == "Read"),

                ResolvedMessages = await query
                    .CountAsync(x => x.Status == "Resolved"),

                Search = search,

                Status = status,

                Category = category
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    x.FullName.Contains(search) ||
                    x.Email.Contains(search) ||
                    x.Subject.Contains(search) ||
                    x.Message.Contains(search));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x =>
                    x.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(x =>
                    x.Category == category);
            }

            int total = await query.CountAsync();

            model.TotalPages = Math.Max(
                1,
                (int)Math.Ceiling(
                    total / (double)pageSize));

            model.CurrentPage = Math.Clamp(
                page,
                1,
                model.TotalPages);

            model.Messages = await query
                .OrderByDescending(x =>
                    x.Status == "Unread")
                .ThenByDescending(x =>
                    x.CreatedAt)
                .ThenByDescending(x =>
                    x.ContactMessageId)
                .Skip((model.CurrentPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return View(model);
        }

        // =====================================
        // 2. MESSAGE DETAILS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var message = await _context
                .ContactMessages
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.ContactMessageId == id);

            if (message == null)
            {
                return NotFound();
            }

            return View(message);
        }

        // =====================================
        // 3. CHANGE MESSAGE STATUS
        // =====================================

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status)
        {
            string[] allowed =
            {
                "Unread",
                "Read",
                "Resolved"
            };

            if (!allowed.Contains(status))
            {
                return BadRequest("Invalid status.");
            }

            var adminIdValue =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                adminIdValue,
                out int adminId))
            {
                return Unauthorized();
            }

            bool activeAdmin = await _context.Users
                .AnyAsync(x =>
                    x.UserId == adminId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Admin");

            if (!activeAdmin)
            {
                return Forbid();
            }

            var message = await _context
                .ContactMessages
                .FirstOrDefaultAsync(x =>
                    x.ContactMessageId == id);

            if (message == null)
            {
                return NotFound();
            }

            var now = DateTime.Now;

            message.Status = status;

            message.HandledByUserId = adminId;

            if (status == "Unread")
            {
                message.ReadAt = null;

                message.ResolvedAt = null;
            }

            if (status == "Read")
            {
                message.ReadAt ??= now;

                message.ResolvedAt = null;
            }

            if (status == "Resolved")
            {
                message.ReadAt ??= now;

                message.ResolvedAt ??= now;
            }

            await _context.SaveChangesAsync();

            TempData["ContactAdminSuccess"] =
                $"Message marked as {status}.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }
    }
}