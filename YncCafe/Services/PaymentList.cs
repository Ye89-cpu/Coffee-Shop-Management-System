using CoffeeShopTestDb.Data.Business;
using CoffeeShopTestDb.Models.Business;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services;

public sealed record PaymentList(List<Payment> Rows, DateTime? From, DateTime? To,
    int PageNumber, int Pages, int Count, string? Filter, int? Number, bool RefundMode)
{
    public const int Size = 10;
    public static readonly string[] Filters = { "Pending", "Approved", "Claimed", "Rejected", "PartiallyRefunded", "Refunded", "Paid" };

    public static bool Valid(DateTime? from, DateTime? to, string? filter, int? number) =>
        (from == null || to == null || from.Value.Date <= to.Value.Date)
        && from is not { Year: < 1753 } && to is not { Year: < 1753 }
        && (to == null || to.Value.Date < DateTime.MaxValue.Date)
        && (filter == null || Filters.Contains(filter)) && number is not <= 0;

    public static async Task<PaymentList> LoadAsync(CoffeeShopBusinessDbContext db, DateTime? from,
        DateTime? to, int pageNumber, string? filter, int? number, bool refundMode)
    {
        var q = db.Payments.AsNoTracking();
        if (refundMode)
            q = q.Where(p => p.Status=="Paid" || p.Status=="PartiallyRefunded" || p.Status=="Refunded");
        if (from.HasValue)
        {
            var start = from.Value.Date;
            q = q.Where(p=>p.PaidAt>=start);
        }
        if (to.HasValue)
        {
            var end = to.Value.Date.AddDays(1);
            q = q.Where(p=>p.PaidAt<end);
        }
        if (number.HasValue) q = q.Where(p=>p.PaymentId==number || p.OrderId==number);
        q = filter switch {
            "Pending" => q.Where(p=>p.Refunds.Any(r=>r.Status=="Pending")),
            "Approved" => q.Where(p=>p.Refunds.Any(r=>r.Status=="Approved" && r.PayoutStartedByUserId==null)),
            "Claimed" => q.Where(p=>p.Refunds.Any(r=>r.Status=="Approved" && r.PayoutStartedByUserId!=null)),
            "Rejected" => q.Where(p=>p.Refunds.Any(r=>r.Status=="Rejected")),
            null => q,
            _ => q.Where(p=>p.Status==filter)
        };
        int count=await q.CountAsync();
        int pages=count==0 ? 1 : 1+(count-1)/Size;
        int page=Math.Clamp(pageNumber,1,pages);
        var sorted=refundMode
            ? q.OrderByDescending(p=>p.Refunds.Any(r=>r.Status=="Pending" || r.Status=="Approved"))
               .ThenByDescending(p=>p.PaidAt).ThenByDescending(p=>p.PaymentId)
            : q.OrderByDescending(p=>p.PaidAt).ThenByDescending(p=>p.PaymentId);
        var rows=await sorted.Skip((page-1)*Size).Take(Size).Include(p=>p.Order)
            .ThenInclude(o=>o.CafeTable).Include(p=>p.Refunds).ToListAsync();
        return new PaymentList(rows,from,to,page,pages,count,filter,number,refundMode);
    }
}
