using CoffeeShopTestDb.Models.Business;
using CoffeeShopTestDb.Services.Business;
using CoffeeShopTestDb.ViewModels.Business;

int passed = 0, failed = 0;
void Test(string name, Action action, bool reject=false)
{
    try
    {
        action();
        if (reject) throw new Exception("Expected rejection");
    }
    catch (OrderReservationException) when (reject) { }
    catch (Exception ex) { Console.WriteLine($"FAIL {name} - {ex.Message}"); failed++; return; }
    passed++;
    Console.WriteLine($"PASS {name}");
}
static void Expect(bool value)
{
    if (!value) throw new Exception("Unexpected price, quantity or label");
}
static MenuOptionPart Part(int id, decimal n, string unit) => new()
{
    RawItemId=id, Amount=n, BaseUnit=unit,
    RawItem=new RawItem { RawItemId=id, IsActive=true, BaseUnit=unit }
};
static ChoicePlan Run(decimal quote, int size, int[] extras,
    Action<Dictionary<int,MenuOption>>? mutate=null, string type="MadeToOrder")
{
    var menu = new Menu { MenuId=1, Name="Iced Latte", MenuType=type, SellingPrice=3500m };
    var line = new CustomerCartLine { MenuId=1, Quantity=2, SizeId=size,
        ExtraIds=extras.ToList(), DisplayedUnitPrice=quote };
    var choices = new Dictionary<int,MenuOption> {
        [10] = new() { MenuId=1, MenuOptionId=10, Name="Large", Enabled=true, IsSize=true,
            Price=4500m, Parts=[Part(2,.200m,"L"),Part(1,.024m,"kg")] },
        [11] = new() { MenuId=1, MenuOptionId=11, Name="Extra Milk", Enabled=true,
            Price=500m, Parts=[Part(2,.050m,"L")] },
        [12] = new() { MenuId=1, MenuOptionId=12, Name="Syrup", Enabled=true,
            Price=700m, Parts=[Part(20,.015m,"L")] }
    };
    mutate?.Invoke(choices);
    return ChoicePlanner.Apply(menu,line,new Dictionary<int,decimal>{
        [1]=.036m,[2]=.300m,[4]=.020m,[5]=.240m},choices);
}
Test("standard",()=>{ var p=Run(3500,0,[]); Expect(p.Summary==null && p.Required[2]==.3m); });
Test("size replaces specified quantities",()=>{var p=Run(4500,10,[]);Expect(p.Required[2]==.4m && p.Required[1]==.048m);});
Test("milk and large x2",()=>{
    var p=Run(5000,10,[11]);
    Expect(p.Price*2==10000 && p.Required[2]==.500m && p.Required[1]==.048m &&
        p.Required[4]==.020m && p.Required[5]==.240m &&
        p.Summary!.Contains("Large") && p.Summary.Contains("Extra Milk"));
});
Test("standard with milk",()=>Expect(Run(4000,0,[11]).Required[2]==.4m));
Test("two extras including new ingredient",()=>{var p=Run(5700,10,[12,11]);Expect(p.Required[20]==.03m && p.Required[2]==.5m);});
Test("tampered price",()=>Run(3500,10,[11]),true);
Test("duplicate extra",()=>Run(4500,0,[11,11]),true);
Test("retired option",()=>Run(4500,10,[],d=>d[10].Enabled=false),true);
Test("wrong menu",()=>Run(4000,0,[11],d=>d[11].MenuId=99),true);
Test("unknown size",()=>Run(3500,99,[]),true);
Test("size as extra",()=>Run(8000,0,[10]),true);
Test("invalid unit",()=>Run(4000,0,[11],d=>d[11].Parts[0].BaseUnit="ml"),true);
Test("inactive ingredient",()=>Run(4000,0,[11],d=>d[11].Parts[0].RawItem.IsActive=false),true);
Test("fractional pieces",()=>Run(4000,0,[11],d=>d[11].Parts=[Part(22,.5m,"pcs")]),true);
Test("linked product cannot have add-ons",()=>Run(4000,0,[11],type:"FinishedProduct"),true);
Test("invalid size ingredient",()=>Run(4500,10,[],d=>d[10].Parts=[Part(70,1m,"pcs")]),true);
static byte[] Upload(byte[] input)
{
    using var stream = new MemoryStream(input);
    var file = new Microsoft.AspNetCore.Http.FormFile(stream,0,input.Length,"Photo","test.jpg");
    return MenuImage.ConvertAsync(file,CancellationToken.None).GetAwaiter().GetResult();
}
Test("PNG upload to JPEG",()=>{
    var result=Upload(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAgAAAAECAIAAAA8r+mnAAAAEklEQVR4nGP8z4AdMOEQJ0MCAGSRAQfIidsoAAAAAElFTkSuQmCC"));
    Expect(result.Length>4 && result[0]==255 && result[1]==216 && result[^2]==255 && result[^1]==217);
});
Test("JPEG upload to JPEG",()=>{
    var result=Upload(Convert.FromBase64String("/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/2wBDAQkJCQwLDBgNDRgyIRwhMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjIyMjL/wAARCAAEAAgDASIAAhEBAxEB/8QAHwAAAQUBAQEBAQEAAAAAAAAAAAECAwQFBgcICQoL/8QAtRAAAgEDAwIEAwUFBAQAAAF9AQIDAAQRBRIhMUEGE1FhByJxFDKBkaEII0KxwRVS0fAkM2JyggkKFhcYGRolJicoKSo0NTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW19jZ2uHi4+Tl5ufo6erx8vP09fb3+Pn6/8QAHwEAAwEBAQEBAQEBAQAAAAAAAAECAwQFBgcICQoL/8QAtREAAgECBAQDBAcFBAQAAQJ3AAECAxEEBSExBhJBUQdhcRMiMoEIFEKRobHBCSMzUvAVYnLRChYkNOEl8RcYGRomJygpKjU2Nzg5OkNERUZHSElKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6goOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4uPk5ebn6Onq8vP09fb3+Pn6/9oADAMBAAIRAxEAPwDi6KKK+ZP3E//Z"));
    Expect(result.Length>4 && result[0]==255 && result[1]==216 && result[^2]==255 && result[^1]==217);
});
Test("invalid photo refused",()=>{
    try { Upload(new byte[] { 1,2,3,4,5 }); }
    catch (InvalidDataException) { return; }
    throw new Exception("Invalid content accepted");
});
Test("oversized photo refused",()=>{
    try { Upload(new byte[5242881]); }
    catch (InvalidDataException) { return; }
    throw new Exception("Oversized photo accepted");
});
Console.WriteLine($"{passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
