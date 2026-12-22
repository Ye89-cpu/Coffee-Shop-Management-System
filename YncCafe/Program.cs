using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models;
using CoffeeShopTestDb.Services;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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
});

// =====================================
// 4. AUTHORIZATION
// =====================================

builder.Services.AddAuthorization();

// =====================================
// 5. MVC SERVICES
// =====================================

builder.Services.AddControllersWithViews();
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
builder.Services.AddScoped<LoyaltyService>();
// Phase 12 - Business Analytics
builder.Services.AddScoped<ReportsService>();

builder.Services.AddHostedService<ReservationExpiryWorker>();

builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ProductionService>();

// =====================================
// 6. BUILD APPLICATION
// =====================================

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

// Authentication MUST come before Authorization
app.UseAuthentication();
app.UseAuthorization();

// =====================================
// 8. ROUTES
// =====================================

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// =====================================
// 9. RUN
// =====================================

app.Run();