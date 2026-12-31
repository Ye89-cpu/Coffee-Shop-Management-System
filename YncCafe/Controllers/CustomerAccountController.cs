using CoffeeShopTestDb.Services;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.ViewModels.Customer;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    [AutoValidateAntiforgeryToken]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class CustomerAccountController : Controller
    {
        private const string CustomerScheme =
            "CustomerScheme";

        private readonly CoffeeShopDbContext _context;

        private readonly CoffeeShopBusinessDbContext
            _businessContext;

        private readonly IPasswordHasher<User>
            _passwordHasher;

        private readonly ILogger<CustomerAccountController>
            _logger;

        public CustomerAccountController(
            CoffeeShopDbContext context,
            CoffeeShopBusinessDbContext businessContext,
            IPasswordHasher<User> passwordHasher,
            ILogger<CustomerAccountController> logger)
        {
            _context = context;

            _businessContext = businessContext;

            _passwordHasher = passwordHasher;

            _logger = logger;
        }

        // ==========================================
        // 1. CUSTOMER REGISTER
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("CustomerAuthLimit")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Register(
            CustomerRegisterViewModel model)
        {
            if (!Request.IsHttps)
            {
                return Json(new
                {
                    success = false,
                    message = "Please use HTTPS to register."
                });
            }

            if (!ModelState.IsValid)
            {
                return ValidationErrors();
            }

            string email =
                model.Email.Trim().ToLowerInvariant();

            string fullName = model.FullName.Trim();

            if (fullName.Length < 2)
            {
                return Json(new
                {
                    success = false,
                    message = "Enter your full name."
                });
            }

            // Check duplicate Gmail

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == email);

            if (emailExists)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "This Gmail address is already registered."
                });
            }

            // Find Customer Role

            var customerRole = await _context.Roles
                .FirstOrDefaultAsync(r =>
                    r.RoleName == "Customer" &&
                    r.IsActive);

            if (customerRole == null)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "Customer registration is unavailable."
                });
            }

            // Optional Profile Photo

            byte[]? photo = null;

            if (model.ProfilePhoto != null &&
                model.ProfilePhoto.Length > 0)
            {
                try
                {
                    photo = await
                        CoffeeShopTestDb.Services.Business
                            .MenuImage.ConvertAsync(
                                model.ProfilePhoto,
                                HttpContext.RequestAborted
                            );

                    if (photo.Length > 5 * 1024 * 1024)
                    {
                        throw new InvalidDataException();
                    }
                }
                catch (InvalidDataException)
                {
                    return Json(new
                    {
                        success = false,
                        message =
                            "Upload a valid JPG or PNG image under 5 MB."
                    });
                }
            }

            // Create User

            var user = new User
            {
                FullName = fullName,

                Email = email,

                RoleId = customerRole.RoleId,

                IsActive = true,

                CreatedAt = DateTime.Now
            };

            // Secure Password Hashing

            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    model.Password
                );

            // Create Customer Profile

            var profile = new CustomerProfile
            {
                User = user,

                Age = model.Age!.Value,

                Gender = model.Gender,

                ProfilePhoto = photo,

                CreatedAt = DateTime.Now
            };

            try
            {
                _context.CustomerProfiles.Add(profile);

                // Save User and Profile together

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sql &&
                      (sql.Number == 2601 ||
                       sql.Number == 2627))
            {
                return Json(new
                {
                    success = false,
                    message =
                        "This account already exists."
                });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Customer registration failed."
                );

                return Json(new
                {
                    success = false,
                    message =
                        "Registration failed. Please try again."
                });
            }

            // Auto Login after Registration

            await SignInCustomerAsync(user, false);

            return Json(new
            {
                success = true,

                message =
                    "Welcome to Ync Cafe! Your account has been created.",

                fullName = user.FullName
            });
        }

        // ==========================================
        // 2. CUSTOMER LOGIN
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("CustomerAuthLimit")]
        public async Task<IActionResult> Login(
            CustomerLoginViewModel model)
        {
            if (!Request.IsHttps)
            {
                return Json(new
                {
                    success = false,
                    message = "Please use HTTPS to sign in."
                });
            }

            if (!ModelState.IsValid)
            {
                return ValidationErrors();
            }

            string email =
                model.Email.Trim().ToLowerInvariant();

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u =>
                    u.Email == email &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Customer");

            if (user == null)
            {
                return InvalidLogin();
            }

            var result =
                LoginGuard.Verify(_passwordHasher, user, model.Password);

            if (result ==
                PasswordVerificationResult.Failed)
            {
                return InvalidLogin();
            }

            if (result ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(
                        user,
                        model.Password
                    );

                await _context.SaveChangesAsync();
            }

            await SignInCustomerAsync(
                user,
                model.RememberMe
            );

            return Json(new
            {
                success = true,

                message = "Login successful.",

                fullName = user.FullName,

                returnUrl = Url.IsLocalUrl(model.ReturnUrl)
                    ? model.ReturnUrl
                    : null
            });
        }

        // ==========================================
        // 3. CUSTOMER LOGOUT
        // ==========================================

        // GET only prepares a customer-bound anti-forgery token or shows
        // the accessible confirmation screen. It never signs anyone out.
        [HttpGet]
        [ActionName(nameof(Logout))]
        [Authorize(AuthenticationSchemes = CustomerScheme, Roles = "Customer")]
        public IActionResult ConfirmLogout(
            [FromServices] IAntiforgery antiforgery,
            bool prepare = false)
        {
            if (!prepare)
                return View("LogoutConfirmation");

            var tokens = antiforgery.GetAndStoreTokens(HttpContext);
            return Json(new
            {
                fieldName = tokens.FormFieldName,
                requestToken = tokens.RequestToken
            });
        }

        // Authorization selects the same CustomerScheme before MVC validates
        // the request token. The staff cookie and its identity stay separate.
        [HttpPost]
        [Authorize(AuthenticationSchemes = CustomerScheme, Roles = "Customer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CustomerScheme);
            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // 4. CUSTOMER PROFILE PHOTO
        // ==========================================

        [HttpGet]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        public async Task<IActionResult> ProfilePhoto()
        {
            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!int.TryParse(id, out int userId))
            {
                return Unauthorized();
            }

            var photo = await _context.CustomerProfiles
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .Select(p => p.ProfilePhoto)
                .FirstOrDefaultAsync();

            if (photo == null || photo.Length == 0)
            {
                return NotFound();
            }

            return File(photo, "image/jpeg");
        }

        // ==========================================
        // 5. CURRENT CUSTOMER INFORMATION
        // ==========================================
        // TEST CUSTOMER ACCOUNT ROUTING

        [HttpGet("/CustomerAccount/TestAccount")]
        [AllowAnonymous]
        public IActionResult TestAccount()
        {
            return Content(
                "Customer Account Controller is working!"
            );
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> CurrentCustomer()
        {
            var auth =
                await HttpContext.AuthenticateAsync(
                    CustomerScheme
                );

            if (!auth.Succeeded ||
                auth.Principal == null)
            {
                return Json(new
                {
                    isLoggedIn = false
                });
            }

            var id = auth.Principal.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!int.TryParse(id, out int userId))
            {
                return Json(new
                {
                    isLoggedIn = false
                });
            }

            var profile = await _context.CustomerProfiles
                .AsNoTracking()
                .Where(p =>
                    p.UserId == userId &&
                    p.User.IsActive &&
                    p.User.Role.RoleName == "Customer")
                .Select(p => new
                {
                    p.User.FullName,

                    p.User.Email,

                    p.Age,

                    p.Gender,

                    HasPhoto = p.ProfilePhoto != null
                })
                .FirstOrDefaultAsync();

            if (profile == null)
            {
                return Json(new
                {
                    isLoggedIn = false
                });
            }

            return Json(new
            {
                isLoggedIn = true,

                fullName = profile.FullName,

                email = profile.Email,

                age = profile.Age,

                gender = profile.Gender,

                hasPhoto = profile.HasPhoto
            });
        }

        // ==========================================
        // 6. CREATE CUSTOMER LOGIN COOKIE
        // ==========================================

        private async Task SignInCustomerAsync(
            User user,
            bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString()
                ),

                new Claim(
                    ClaimTypes.Name,
                    user.FullName
                ),

                new Claim(
                    ClaimTypes.Email,
                    user.Email
                ),

                new Claim(
                    ClaimTypes.Role,
                    "Customer"
                )
            };

            var identity = new ClaimsIdentity(
                claims,
                CustomerScheme
            );

            var principal =
                new ClaimsPrincipal(identity);

            var properties =
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,

                    AllowRefresh = true,

                    ExpiresUtc = rememberMe
                        ? DateTimeOffset.UtcNow.AddDays(7)
                        : DateTimeOffset.UtcNow.AddHours(12)
                };

            await HttpContext.SignInAsync(
                CustomerScheme,
                principal,
                properties
            );
        }

        // ==========================================
        // 7. VALIDATION ERRORS
        // ==========================================

        private IActionResult ValidationErrors()
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(e =>
                    !string.IsNullOrWhiteSpace(e))
                .Distinct()
                .ToList();

            return Json(new
            {
                success = false,

                message = errors.FirstOrDefault()
                    ?? "Please check your information.",

                errors
            });
        }

        // ==========================================
        // 8. INVALID LOGIN
        // ==========================================

        private IActionResult InvalidLogin()
        {
            return Json(new
            {
                success = false,

                message =
                    LoginGuard.Message
            });
        }

        // ==========================================
        // 9. CUSTOMER MY ACCOUNT
        // ==========================================

        [HttpGet("/CustomerAccount/MyAccount")]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        public async Task<IActionResult> MyAccount()
        {
            // Get current customer ID

            var userIdValue =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );

            if (!int.TryParse(
                userIdValue,
                out int userId))
            {
                return Unauthorized();
            }

            // Get customer information

            var customer =
                await _context.CustomerProfiles
                    .AsNoTracking()
                    .Where(p =>
                        p.UserId == userId &&
                        p.User.IsActive &&
                        p.User.Role.IsActive &&
                        p.User.Role.RoleName == "Customer")
                    .Select(p =>
                        new CustomerAccountViewModel
                        {
                            UserId = p.UserId,

                            FullName = p.User.FullName,

                            Email = p.User.Email,

                            Age = p.Age,

                            Gender = p.Gender,

                            HasPhoto =
                                p.ProfilePhoto != null,

                            CreatedAt =
                                p.User.CreatedAt
                        })
                    .FirstOrDefaultAsync();

            if (customer == null)
            {
                return NotFound(
                    "Customer profile was not found."
                );
            }

            // Get loyalty ticket balance

            var loyalty =
                await _businessContext
                    .CustomerLoyaltyBalances
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.UserId == userId);

            customer.TotalCupBalance =
                loyalty?.TotalCupBalance ?? 0;

            customer.AvailableRewards =
                loyalty?.AvailableRewards ?? 0;

            customer.CurrentStamps =
                loyalty?.CurrentStamps ?? 0;

            // Return My Account Page

            return View("MyAccount", customer);
        }

        // ==========================================
        // 10. UPDATE CUSTOMER PROFILE
        // ==========================================

        [HttpPost]
        [EnableRateLimiting("CustomerAuthLimit")]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UpdateProfile(
            CustomerEditProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] =
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .FirstOrDefault(x =>
                            !string.IsNullOrWhiteSpace(x))
                    ?? "Please check your information.";

                return RedirectToAction(nameof(MyAccount));
            }

            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int userId))
            {
                return Unauthorized();
            }

            var profile = await _context.CustomerProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p =>
                    p.UserId == userId &&
                    p.User.IsActive &&
                    p.User.Role.IsActive &&
                    p.User.Role.RoleName == "Customer");

            if (profile == null)
            {
                return NotFound();
            }

            var user = profile.User;

            // Verify current password

            var verification =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.CurrentPassword);

            if (verification ==
                PasswordVerificationResult.Failed)
            {
                TempData["ProfileError"] =
                    "Current password is incorrect.";

                return RedirectToAction(nameof(MyAccount));
            }

            string email =
                model.Email.Trim().ToLowerInvariant();

            string fullName =
                model.FullName.Trim();

            if (fullName.Length < 2)
            {
                TempData["ProfileError"] =
                    "Please enter a valid name.";

                return RedirectToAction(nameof(MyAccount));
            }

            // Check duplicate email

            bool duplicateEmail = await _context.Users
                .AnyAsync(u =>
                    u.Email == email &&
                    u.UserId != userId);

            if (duplicateEmail)
            {
                TempData["ProfileError"] =
                    "This Gmail address is already registered.";

                return RedirectToAction(nameof(MyAccount));
            }

            // Photo management

            if (model.RemovePhoto)
            {
                profile.ProfilePhoto = null;
            }
            else if (model.ProfilePhoto != null &&
                     model.ProfilePhoto.Length > 0)
            {
                try
                {
                    var photo = await
                        CoffeeShopTestDb.Services.Business
                            .MenuImage.ConvertAsync(
                                model.ProfilePhoto,
                                HttpContext.RequestAborted);

                    if (photo.Length > 5 * 1024 * 1024)
                    {
                        throw new InvalidDataException();
                    }

                    profile.ProfilePhoto = photo;
                }
                catch (InvalidDataException)
                {
                    TempData["ProfileError"] =
                        "Upload a JPG or PNG image under 5 MB.";

                    return RedirectToAction(nameof(MyAccount));
                }
            }

            // Update customer information

            user.FullName = fullName;
            user.Email = email;

            profile.Age = model.Age!.Value;
            profile.Gender = model.Gender;
            profile.UpdatedAt = DateTime.Now;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Customer profile update failed.");

                TempData["ProfileError"] =
                    "Unable to update your profile.";

                return RedirectToAction(nameof(MyAccount));
            }

            await SignInCustomerAsync(user, false);

            TempData["ProfileSuccess"] =
                "Your profile has been updated successfully.";

            return RedirectToAction(nameof(MyAccount));
        }

        // ==========================================
        // 11. CUSTOMER ORDER HISTORY
        // ==========================================

        [HttpGet]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        public async Task<IActionResult> OrderHistory()
        {
            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int userId))
            {
                return Unauthorized();
            }

            var orders = await _businessContext.Orders
                .AsNoTracking()
                .Where(o => o.CustomerUserId == userId)
                .OrderByDescending(o => o.OrderedAt)
                .Select(o => new CustomerOrderHistoryViewModel
                {
                    OrderId = o.OrderId,

                    OrderedAt = o.OrderedAt,

                    Status = o.Status,

                    OrderSource = o.OrderSource,

                    TotalAmount = o.TotalAmount,

                    Items = o.OrderItems
                        .Select(i => new CustomerOrderLineViewModel
                        {
                            MenuName = i.Menu.Name +
                                (i.OptionSummary == null
                                    ? ""
                                    : " · " + i.OptionSummary),

                            Quantity = i.Quantity,

                            UnitPrice = i.UnitPrice
                        })
                        .ToList()
                })
                .ToListAsync();

            return View(orders);
        }

        // ==========================================
        // 12. CHANGE CUSTOMER PASSWORD
        // ==========================================

        [HttpPost]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        [EnableRateLimiting("CustomerAuthLimit")]
        public async Task<IActionResult> ChangePassword(
            CustomerChangePasswordViewModel model)
        {
            if (!Request.IsHttps)
            {
                return BadRequest("HTTPS is required.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] =
                    ModelState.Values
                        .SelectMany(x => x.Errors)
                        .Select(x => x.ErrorMessage)
                        .FirstOrDefault(x =>
                            !string.IsNullOrWhiteSpace(x))
                    ?? "Please check your password.";

                return RedirectToAction(nameof(MyAccount));
            }

            var id = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(id, out int userId))
            {
                return Unauthorized();
            }

            var user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Role.IsActive &&
                    x.Role.RoleName == "Customer");

            if (user == null)
            {
                return NotFound();
            }

            var result =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.CurrentPassword);

            if (result == PasswordVerificationResult.Failed)
            {
                TempData["ProfileError"] =
                    "Your current password is incorrect.";

                return RedirectToAction(nameof(MyAccount));
            }

            if (model.CurrentPassword == model.NewPassword)
            {
                TempData["ProfileError"] =
                    "Please choose a different password.";

                return RedirectToAction(nameof(MyAccount));
            }

            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    model.NewPassword);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(
                    ex,
                    "Customer password update failed.");

                TempData["ProfileError"] =
                    "Unable to change your password.";

                return RedirectToAction(nameof(MyAccount));
            }

            await SignInCustomerAsync(user, false);

            TempData["ProfileSuccess"] =
                "Password changed successfully.";

            return RedirectToAction(nameof(MyAccount));
        }

        // ==========================================
        // 13. CUSTOMER REWARD HISTORY
        // ==========================================

        [HttpGet("/CustomerAccount/RewardHistory")]
        [Authorize(
            AuthenticationSchemes = CustomerScheme,
            Roles = "Customer")]
        public async Task<IActionResult> RewardHistory()
        {
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Unauthorized();
            }

            var transactions = await _businessContext
                .CustomerLoyaltyTransactions
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            _logger.LogInformation(
                "Customer {UserId} has {Count} reward transactions.",
                userId,
                transactions.Count);

            return View(
                "~/Views/CustomerAccount/RewardHistory.cshtml",
                transactions);
        }
    }
}