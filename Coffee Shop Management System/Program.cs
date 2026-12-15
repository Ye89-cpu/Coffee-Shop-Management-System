
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Services;
using Coffee_Shop_Management_System.Services.Purchasing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CoffeeShopDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<RawItemService>();
builder.Services.AddScoped<SupplierDeliveryService>();

builder.Services.AddScoped<IInventoryService, StubInventoryService>();
builder.Services.AddScoped<IStockMovementService, StubStockMovementService>();
builder.Services.AddScoped<IPriceChangeService, StubPriceChangeService>();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<StockMovementService>();
builder.Services.AddScoped<FefoStockService>();
builder.Services.AddScoped<PriceChangeService>();
builder.Services.AddScoped<ReportsService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
