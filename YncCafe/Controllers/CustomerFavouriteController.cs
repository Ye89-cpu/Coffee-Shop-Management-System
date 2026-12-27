using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [Authorize(
        AuthenticationSchemes = "CustomerScheme",
        Roles = "Customer")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerFavouriteController : Controller
    {
        private readonly CoffeeShopDbContext _auth;

        private readonly CoffeeShopBusinessDbContext _db;

        private readonly IAntiforgery _antiforgery;

        public CustomerFavouriteController(
            CoffeeShopDbContext auth,
            CoffeeShopBusinessDbContext db,
            IAntiforgery antiforgery)
        {
            _auth = auth;
            _db = db;
            _antiforgery = antiforgery;
        }

        // ======================================
        // GET CURRENT CUSTOMER
        // ======================================

        private async Task<int?> GetCustomerIdAsync()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(value, out int userId))
            {
                return null;
            }

            var valid = await _auth.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.UserId == userId &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Customer");

            return valid ? userId : null;
        }

        // ======================================
        // 1. MY FAVOURITES PAGE
        // ======================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
            {
                return Unauthorized();
            }

            var items = await (
                from favourite in _db.CustomerFavourites
                    .AsNoTracking()

                join menu in _db.Menus
                    .AsNoTracking()

                on favourite.MenuId equals menu.MenuId

                where favourite.UserId == customerId.Value

                orderby favourite.CreatedAt descending,
                    favourite.FavouriteId descending

                select new FavouriteMenuItemVM
                {
                    FavouriteId = favourite.FavouriteId,

                    MenuId = menu.MenuId,

                    Name = menu.Name,

                    Description = menu.Description,

                    SellingPrice = menu.SellingPrice,

                    IsAvailable = menu.IsAvailable,

                    CreatedAt = favourite.CreatedAt
                }
            ).ToListAsync();

            var model = new CustomerFavouriteIndexVM
            {
                TotalFavourites = items.Count,

                Items = items
            };

            return View(model);
        }

        // ======================================
        // 2. GET FAVOURITE IDS AND AJAX TOKEN
        // ======================================

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
            {
                return Unauthorized();
            }

            var ids = await _db.CustomerFavourites
                .AsNoTracking()
                .Where(x => x.UserId == customerId.Value)
                .Select(x => x.MenuId)
                .ToListAsync();

            var tokens = _antiforgery
                .GetAndStoreTokens(HttpContext);

            return Json(new
            {
                success = true,
                ids,
                count = ids.Count,
                token = tokens.RequestToken
            });
        }

        // ======================================
        // 3. ADD FAVOURITE
        // ======================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int menuId)
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
            {
                return Unauthorized();
            }

            if (menuId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid menu item."
                });
            }

            var menuExists = await _db.Menus
                .AsNoTracking()
                .AnyAsync(m => m.MenuId == menuId);

            if (!menuExists)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Menu item not found."
                });
            }

            var exists = await _db.CustomerFavourites
                .AnyAsync(x =>
                    x.UserId == customerId.Value &&
                    x.MenuId == menuId);

            if (!exists)
            {
                var favourite = new CustomerFavourite
                {
                    UserId = customerId.Value,

                    MenuId = menuId,

                    CreatedAt = DateTime.Now
                };

                _db.CustomerFavourites.Add(favourite);

                try
                {
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                    when (ex.InnerException is SqlException sql &&
                          (sql.Number == 2601 ||
                           sql.Number == 2627))
                {
                    // Another request already saved this item.

                    _db.Entry(favourite).State =
                        EntityState.Detached;
                }
            }

            var count = await _db.CustomerFavourites
                .CountAsync(x =>
                    x.UserId == customerId.Value);

            return Json(new
            {
                success = true,
                isFavourite = true,
                count,
                message = "Added to your favourites."
            });
        }

        // ======================================
        // 4. REMOVE FAVOURITE
        // ======================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int menuId)
        {
            var customerId = await GetCustomerIdAsync();

            if (customerId == null)
            {
                return Unauthorized();
            }

            if (menuId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid menu item."
                });
            }

            await _db.CustomerFavourites
                .Where(x =>
                    x.UserId == customerId.Value &&
                    x.MenuId == menuId)
                .ExecuteDeleteAsync();

            var count = await _db.CustomerFavourites
                .CountAsync(x =>
                    x.UserId == customerId.Value);

            return Json(new
            {
                success = true,
                isFavourite = false,
                count,
                message = "Removed from your favourites."
            });
        }
    }
}