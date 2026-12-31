using System.Security.Claims;
using CoffeeShopTestDb.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services;

public sealed class CounterAccess(CoffeeShopDbContext db) : IAsyncAuthorizationFilter
{
    public const int Orders=1, Collect=2, History=4, Request=8, Payout=16,
        Menu=32, Tables=64, Inventory=128, Conversion=256, Deliveries=512, Receive=1024;
    public static readonly (int Key, string Label)[] Options = {
        (Orders,"View, confirm and reject orders"),
        (Collect,"Collect payments and print own receipts from confirmed orders"),
        (History,"View all payment history and receipts"),
        (Request,"View refund records and submit requests"),
        (Payout,"View refunds, claim payouts and record money returned"),
        (Menu,"View menu and check availability"),
        (Tables,"View tables and print QR codes"),
        (Inventory,"View ingredients, stock movements and expiry"),
        (Conversion,"View and preview unit conversions"),
        (Deliveries,"View suppliers and delivery history"),
        (Receive,"Receive deliveries and import Excel files")
    };
    private int mask;
    public bool Has(int bits) => (mask & bits) != 0;
    public static bool TryMask(int[]? keys, out int result)
    {
        result=0;
        foreach(var k in keys ?? Array.Empty<int>())
        {
            if(!Options.Any(x=>x.Key==k)) return false;
            result |= k;
        }
        return true;
    }

    public static Task<int> ReadAsync(CoffeeShopDbContext context,int id) =>
        context.Database.SqlQuery<int>($"SELECT RightsMask AS [Value] FROM dbo.CashierAccess WHERE UserId={id}").SingleOrDefaultAsync();

    public static async Task SaveAsync(CoffeeShopDbContext context,int id,int rights,int editor)
    {
        // Caller owns a transaction. Missing grants default to no access.
        await context.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE dbo.CashierAccess WITH (UPDLOCK,HOLDLOCK)
            SET RightsMask={rights},UpdatedAt=SYSUTCDATETIME(),UpdatedBy={editor} WHERE UserId={id};
            IF @@ROWCOUNT=0 INSERT dbo.CashierAccess(UserId,RightsMask,UpdatedBy)
                VALUES({id},{rights},{editor});");
    }

    public bool Allows(string controller,string action) => controller switch
    {
        "Cashier" => action=="Index",
        "CashierOrder" => Has(Orders),
        "Payment" => action switch {
            "History"=>Has(History), "Receipt"=>Has(History|Collect),
            "Create"=>Has(Orders) && Has(Collect), "Index"=>false, _=>false },
        "Refund" => action switch {
            "RequestRefund"=>Has(Request), "Claim" or "Complete"=>Has(Payout),
            "Index" or "Details" or "Receipt"=>Has(Request|Payout), _=>false },
        "Menu" or "MenuAvailability"=>Has(Menu),
        "CafeTable"=>Has(Tables),
        "RawItem" or "Inventory"=>Has(Inventory),
        "UnitConversion"=>Has(Conversion),
        "Supplier"=>Has(Deliveries),
        "SupplierDelivery"=>action switch {
            "Index" or "Details"=>Has(Deliveries),
            "Create" or "ImportExcel" or "DownloadExcelTemplate"=>Has(Receive), _=>false },
        _=>false
    };

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if(context.ActionDescriptor is not ControllerActionDescriptor action) return;
        var user=context.HttpContext.User;
        if(user.IsInRole("Admin")) { mask=2047; return; }
        if(!user.IsInRole("Cashier")) return;
        var name=action.ControllerName;
        if(name is not ("Cashier" or "CashierOrder" or "Payment" or "Refund" or "Menu" or
            "MenuAvailability" or "CafeTable" or "Inventory" or "RawItem" or "UnitConversion" or
            "Supplier" or "SupplierDelivery")) return;
        if(!int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier),out var id) ||
           !await db.Users.AnyAsync(u=>u.UserId==id && u.IsActive && u.Role.IsActive && u.Role.RoleName=="Cashier"))
        {
            context.Result=new ForbidResult();
            return;
        }
        mask=await ReadAsync(db,id);
        if(!Allows(name,action.ActionName)) context.Result=new ForbidResult();
    }
}
