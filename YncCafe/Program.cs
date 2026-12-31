using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Services;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// =====================================
// 1. DATABASE CONNECTION
// =====================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection not found."
    );

// Authentication Database
builder.Services.AddDbContext<CoffeeShopDbContext>(options =>
    options.UseSqlServer(connectionString)
);

// Business Database

// Business Database
builder.Services.AddDbContext<CoffeeShopBusinessDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sql => sql.MigrationsHistoryTable(
            "__EFMigrationsHistory_Business",
            "dbo"
        )
    )
);


// =====================================
// 2. PASSWORD HASHING
// =====================================

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<
    IAccountAuthenticationService,
    AccountAuthenticationService
>();

// =====================================
// 3. COOKIE AUTHENTICATION
// =====================================

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme
)
.AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "CoffeeShop.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnValidatePrincipal = async context =>
    {
        var principal = context.Principal;
        var role = principal?.FindFirstValue(ClaimTypes.Role);
        var db = context.HttpContext.RequestServices.GetRequiredService<CoffeeShopDbContext>();
        bool valid = int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out int id)
            && (role == "Admin" || role == "Cashier")
            && await db.Users.AsNoTracking().AnyAsync(u => u.UserId == id && u.IsActive &&
                u.Role.IsActive && u.Role.RoleName == role, context.HttpContext.RequestAborted);
        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    };

    // AJAX/fetch requests receive status codes + JSON, not an HTML redirect.
    // This avoids JSON parsing errors when a session expires or permission is denied.
    options.Events.OnRedirectToLogin = context =>
    {
        if (string.Equals(
            context.Request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = "Your session has expired. Please log in again."
            });
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (string.Equals(
            context.Request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = "You do not have permission to perform this action."
            });
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// =====================================
// 4. AUTHORIZATION
// =====================================

// ==========================================
// CUSTOMER AUTHENTICATION
// ==========================================

builder.Services
    .AddAuthentication()
    .AddCookie("CustomerScheme", options =>
    {
        options.Cookie.Name = "YncCafe.Customer";

        options.Cookie.HttpOnly = true;

        options.Cookie.IsEssential = true;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.Always;

        options.Cookie.SameSite =
            SameSiteMode.Lax;

        options.LoginPath = "/";

        options.AccessDeniedPath = "/";

        options.ExpireTimeSpan =
            TimeSpan.FromHours(12);

        options.SlidingExpiration = true;

        options.Events.OnValidatePrincipal =
            async context =>
            {
                var userIdValue =
                    context.Principal?
                        .FindFirst(
                            System.Security.Claims
                                .ClaimTypes.NameIdentifier
                        )?.Value;

                if (!int.TryParse(userIdValue, out int userId))
                {
                    context.RejectPrincipal();
                    return;
                }

                var db = context.HttpContext
                    .RequestServices
                    .GetRequiredService<CoffeeShopDbContext>();

                var valid = await db.Users
                    .AsNoTracking()
                    .AnyAsync(u =>
                        u.UserId == userId &&
                        u.IsActive &&
                        u.Role.IsActive &&
                        u.Role.RoleName == "Customer");

                if (!valid)
                {
                    context.RejectPrincipal();
                }
            };
    });
builder.Services.AddAuthorization();


// =====================================
// 5. MVC SERVICES
// =====================================

builder.Services.AddScoped<CounterAccess>();
builder.Services.AddControllersWithViews(options => options.Filters.AddService<CounterAccess>());
builder.Services.AddScoped<SupplierDeliveryService>();
builder.Services.AddScoped<FefoStockService>();
builder.Services.AddScoped<PriceChangeService>();
builder.Services.AddScoped<UnitConversionService>();
builder.Services.AddScoped<MenuAvailabilityService>();
builder.Services.AddScoped<QrCodeService>();
builder.Services.AddScoped<OrderReservationService>();
builder.Services.AddScoped<CashierOrderService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<RefundService>();
builder.Services.AddScoped<MenuCostService>();
builder.Services.AddScoped<MenuPublishValidationService>();
// Phase 12 - Business Analytics
builder.Services.AddScoped<ReportsService>();

builder.Services.AddHostedService<ReservationExpiryWorker>();

builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ProductionService>();


// =====================================
// 6. BUILD APPLICATION
// =====================================
// ==========================================
// CUSTOMER LOGIN RATE LIMIT
// ==========================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;

    options.AddPolicy<string>(
        "CustomerAuthLimit",
        context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?
                    .ToString() ?? "unknown",

                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,

                    Window = TimeSpan.FromMinutes(1),

                    QueueLimit = 0,

                    AutoReplenishment = true
                }
            )
    );
});
// ================================================
// CUSTOMER ACCOUNT SECURITY
// ================================================

builder.Services.PostConfigure<CookieAuthenticationOptions>(
    "CustomerScheme",
    options =>
    {
        var previousSigningIn =
            options.Events.OnSigningIn;

        var previousValidation =
            options.Events.OnValidatePrincipal;

        // Store account version when signing in

        options.Events.OnSigningIn = async context =>
        {
            if (previousSigningIn != null)
            {
                await previousSigningIn(context);
            }

            var idValue = context.Principal?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(idValue, out int userId) ||
                context.Principal?.Identity
                    is not ClaimsIdentity identity)
            {
                throw new InvalidOperationException(
                    "Invalid customer identity.");
            }

            var db = context.HttpContext
                .RequestServices
                .GetRequiredService<CoffeeShopDbContext>();

            var account = await db.Users
                .AsNoTracking()
                .Where(u =>
                    u.UserId == userId &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Customer")
                .Select(u => new
                {
                    u.CustomerSessionVersion
                })
                .FirstOrDefaultAsync();

            if (account == null)
            {
                throw new InvalidOperationException(
                    "Customer account is unavailable.");
            }

            foreach (var claim in identity
                .FindAll("CustomerSessionVersion")
                .ToList())
            {
                identity.RemoveClaim(claim);
            }

            identity.AddClaim(
                new Claim(
                    "CustomerSessionVersion",
                    account.CustomerSessionVersion.ToString()));
        };

        // Validate session on authenticated requests

        options.Events.OnValidatePrincipal = async context =>
        {
            if (previousValidation != null)
            {
                await previousValidation(context);
            }

            if (context.Principal == null)
            {
                return;
            }

            var idValue = context.Principal
                .FindFirstValue(ClaimTypes.NameIdentifier);

            var versionValue = context.Principal
                .FindFirstValue("CustomerSessionVersion");

            if (!int.TryParse(idValue, out int userId) ||
                !int.TryParse(versionValue, out int version))
            {
                context.RejectPrincipal();

                await context.HttpContext
                    .SignOutAsync("CustomerScheme");

                return;
            }

            var db = context.HttpContext
                .RequestServices
                .GetRequiredService<CoffeeShopDbContext>();

            var valid = await db.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.UserId == userId &&
                    u.IsActive &&
                    u.Role.IsActive &&
                    u.Role.RoleName == "Customer" &&
                    u.CustomerSessionVersion == version);

            if (!valid)
            {
                context.RejectPrincipal();

                await context.HttpContext
                    .SignOutAsync("CustomerScheme");
            }
        };
    });
var app = builder.Build();

// Create initial Admin account if needed
await InitialAdminSeeder.SeedAsync(
    app.Services,
    app.Configuration
);

// =====================================
// 7. MIDDLEWARE
// =====================================

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

bool allowLocalHttp =
    app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>(
        "QrOrdering:AllowLocalHttp");

app.UseWhen(
    context =>
    {
        var path = context.Request.Path;

        bool isGet = HttpMethods.IsGet(context.Request.Method);
        bool isPost = HttpMethods.IsPost(context.Request.Method);

        // MVC puts the order ID in the optional {id} route segment.
        // Accept only the two tracking actions with an optional positive integer.
        static bool IsTrackingPath(PathString pathToCheck, PathString actionPath)
        {
            if (!pathToCheck.StartsWithSegments(actionPath, out PathString rest))
                return false;
            if (!rest.HasValue || rest.Value == "/") return true;
            var segment = rest.Value!.AsSpan(1);
            if (segment.Length > 0 && segment[^1] == '/') segment = segment[..^1];
            return int.TryParse(segment, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var orderId) && orderId > 0;
        }

        bool customerGet =
            isGet &&
            (
                path.Equals(new PathString("/CustomerMenu")) ||
                path.Equals(new PathString("/CustomerMenu/Index")) ||
                IsTrackingPath(path, "/CustomerMenu/Track") ||
                IsTrackingPath(path, "/CustomerMenu/TrackStatus")
            );

        bool customerPost =
            isPost &&
            (
                path.Equals(new PathString("/CustomerMenu/Check")) ||
                path.Equals(new PathString("/CustomerMenu/PlaceOrder"))
            );

        // Only GET/HEAD on the public photo action with a positive numeric ID.
        bool publicPhoto = path.StartsWithSegments("/MenuPhoto/Show", out PathString suffix)
            && suffix.Value is string part && part.Length > 1 && part[0] == '/'
            && int.TryParse(part.AsSpan(1), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var photoId) && photoId > 0;

        // Allow customer CSS and JavaScript
        bool customerAssets =
            (isGet || HttpMethods.IsHead(context.Request.Method)) &&
            (
                publicPhoto ||
                path.Equals(new PathString("/css/catalog.css")) ||
                path.Equals(new PathString("/js/catalog.js")) ||
                path.Equals(new PathString("/css/customer-order.css")) ||
                path.Equals(new PathString("/js/customer-order.js")) ||
                path.Equals(new PathString("/js/customer-tracking.js"))
            );

        return !(allowLocalHttp &&
                 (customerGet ||
                  customerPost ||
                  customerAssets));
    },
    branch =>
    {
        branch.UseHttpsRedirection();
    });

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();

// Authentication MUST come before Authorization
app.UseAuthentication();
app.UseAuthorization();

// =====================================
// 8. ROUTES
// =====================================
app.MapControllers();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// =====================================
// 9. RUN
// =====================================

app.Run();