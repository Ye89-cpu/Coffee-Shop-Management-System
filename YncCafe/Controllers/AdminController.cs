
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.ViewModels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly CoffeeShopDbContext _context;

        private readonly IPasswordHasher<User> _passwordHasher;

        public AdminController(
            CoffeeShopDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // =====================================
        // ADMIN DASHBOARD
        // =====================================

        public IActionResult Index()
        {
            return View();
        }

        // =====================================
        // VIEW ALL USERS
        // =====================================

        public async Task<IActionResult> Users()
        {
            var users = await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.Role.RoleName)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            return View(users);
        }

        // =====================================
        // CREATE CASHIER - GET
        // =====================================

        [HttpGet]
        public IActionResult CreateCashier()
        {
            return View(new CreateCashierViewModel());
        }

        // =====================================
        // CREATE CASHIER - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCashier(
            CreateCashierViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email = model.Email
                .Trim()
                .ToLowerInvariant();

            // Check duplicate email
            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email);

            if (emailExists)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email is already registered."
                );

                return View(model);
            }

            // Find Cashier Role
            var cashierRole = await _context.Roles
                .SingleOrDefaultAsync(r =>
                    r.RoleName == "Cashier" &&
                    r.IsActive
                );

            if (cashierRole == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Active Cashier role was not found."
                );

                return View(model);
            }

            // Create User
            var cashier = new User
            {
                FullName = model.FullName.Trim(),

                Email = email,

                RoleId = cashierRole.RoleId,

                IsActive = true,

                CreatedAt = DateTime.UtcNow
            };

            // Hash Password
            cashier.PasswordHash =
                _passwordHasher.HashPassword(
                    cashier,
                    model.Password
                );

            // Save Database
            _context.Users.Add(cashier);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Email already exists. Please use another email."
                );

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Cashier account created successfully.";

            return RedirectToAction(nameof(Users));
        }
    }
}
