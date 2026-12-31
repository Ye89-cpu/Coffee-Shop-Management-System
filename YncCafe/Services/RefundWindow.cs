using CoffeeShopTestDb.Models.Business;
namespace CoffeeShopTestDb.Services;

public static class RefundWindow
{
    public const int Minutes = 30;
    public static DateTime? Deadline(Payment p)
    {
        if (p.PaidAt is not DateTime paid || paid.Date != p.Order.OrderedAt.Date ||
            paid.Date == DateTime.MaxValue.Date) return null;
        var midnight = paid.Date.AddDays(1);
        return midnight - paid < TimeSpan.FromMinutes(Minutes) ? midnight : paid.AddMinutes(Minutes);
    }
    public static bool Open(Payment p, DateTime now) =>
        p.PaidAt is DateTime paid && paid <= now && Deadline(p) is DateTime end && now < end;
}
