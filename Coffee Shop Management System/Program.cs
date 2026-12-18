
using Coffee_Shop_Management_System.Data;
using Coffee_Shop_Management_System.Services;
using Coffee_Shop_Management_System.Services.Purchasing;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// Database configuration
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

// Database contexts
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddDbContext<CoffeeShopDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Purchasing services
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<RawItemService>();
builder.Services.AddScoped<SupplierDeliveryService>();

// Existing interface registrations
builder.Services.AddScoped<IInventoryService, StubInventoryService>();
builder.Services.AddScoped<IStockMovementService, StubStockMovementService>();
builder.Services.AddScoped<IPriceChangeService, StubPriceChangeService>();

// Inventory services
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<StockMovementService>();
builder.Services.AddScoped<FefoStockService>();
builder.Services.AddScoped<PriceChangeService>();
builder.Services.AddScoped<ReportsService>();

// Unit Conversion service
builder.Services.AddScoped<
    Coffee_Shop_Management_System.Services.UnitConversion.IUnitConversionService,
    Coffee_Shop_Management_System.Services.UnitConversion.UnitConversionService>();

// Authentication
builder.Services.AddDefaultIdentity<IdentityUser>(
    options => options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>();

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();
