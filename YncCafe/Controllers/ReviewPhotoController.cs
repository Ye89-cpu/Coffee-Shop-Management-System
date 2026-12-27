using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class ReviewPhotoController : Controller
    {
        private readonly CoffeeShopBusinessDbContext _db;

        private readonly CoffeeShopDbContext _auth;

        public ReviewPhotoController(
            CoffeeShopBusinessDbContext db,
            CoffeeShopDbContext auth)
        {
            _db = db;
            _auth = auth;
        }

        [HttpGet]
        public async Task<IActionResult> Show(int id)
        {
            var userId = await _db.CustomerReviews
                .AsNoTracking()
                .Where(x =>
                    x.ReviewId == id &&
                    x.Status == "Approved" &&
                    x.ShowProfile &&
                    _db.Orders.Any(o =>
                        o.OrderId == x.OrderId &&
                        o.CustomerUserId == x.CustomerUserId &&
                        o.Status == "Completed"))
                .Select(x => (int?)x.CustomerUserId)
                .FirstOrDefaultAsync();

            if (userId == null)
                return NotFound();

            var photo = await _auth.CustomerProfiles
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId.Value &&
                    x.User.IsActive &&
                    x.User.Role.IsActive &&
                    x.User.Role.RoleName == "Customer")
                .Select(x => x.ProfilePhoto)
                .FirstOrDefaultAsync();

            if (photo == null || photo.Length == 0)
                return NotFound();

            return File(photo, "image/jpeg");
        }
    }
}