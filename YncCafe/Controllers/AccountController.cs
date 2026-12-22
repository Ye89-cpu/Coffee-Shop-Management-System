
using CoffeeShopTestDb.Services;
using CoffeeShopTestDb.ViewModels;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using System.Security.Claims;

namespace CoffeeShopTestDb.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAccountAuthenticationService _authService;

        public AccountController(
            IAccountAuthenticationService authService)
        {
            _authService = authService;
        }

        // =================================
        // LOGIN GET
        // =================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectByRole(
                    User.FindFirst(ClaimTypes.Role)?.Value
                );
            }

            var model = new LoginViewModel
            {
                ReturnUrl = returnUrl
            };

            return View(model);
        }

        // =================================
        // LOGIN POST
        // =================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Authenticate user
            var user = await _authService.AuthenticateAsync(
                model.Email,
                model.Password
            );

            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password."
                );

                return View(model);
            }

            // Allow Admin, Cashier and Customer
            if (user.Role.RoleName != "Admin" &&
                user.Role.RoleName != "Cashier" &&
                user.Role.RoleName != "Customer"
                )
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your role is not authorized."
                );

                return View(model);
            }

            // Create claims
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
                    user.Role.RoleName
                )
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            var principal = new ClaimsPrincipal(identity);

            // Cookie settings
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                AllowRefresh = true
            };

            if (model.RememberMe)
            {
                authProperties.ExpiresUtc =
                    DateTimeOffset.UtcNow.AddDays(7);
            }

            // Sign in
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties
            );

            // Redirect to requested local page
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl)
                && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            // Redirect based on role
            return RedirectByRole(user.Role.RoleName);
        }
        // =================================
        // REGISTER CUSTOMER GET
        // =================================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult RegisterCustomer()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectByRole(
                    User.FindFirst(ClaimTypes.Role)?.Value
                );
            }

            return View(new RegisterCustomerRequest());
        }

        // =================================
        // REGISTER CUSTOMER POST
        // =================================
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterCustomer(
            RegisterCustomerRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            try
            {
                await _authService.RegisterCustomerAsync(
                    request.FullName,
                    request.Email,
                    request.Password
                );

                TempData["SuccessMessage"] =
                    "Registration successful. Please log in.";

                return RedirectToAction("Login", "Account");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message
                );

                return View(request);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message
                );

                return View(request);
            }
        }


        // =================================
        // LOGOUT
        // =================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Login", "Account");
        }

        // =================================
        // ACCESS DENIED
        // =================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // =================================
        // ROLE REDIRECTION
        // =================================

        private IActionResult RedirectByRole(string? role)
        {
            if (role == "Admin")
            {
                return RedirectToAction(
                    "Index",
                    "Admin"
                );
            }

            if (role == "Cashier")
            {
                return RedirectToAction(
                    "Index",
                    "Cashier"
                );
            }

            if (role == "Customer")
            {
                return RedirectToAction(
                    "Index",
                    "Customer"
                );
            }

            return RedirectToAction(
                "AccessDenied",
                "Account"
            );
        }
    }
}
