using CoffeeShopTestDb.Models.Business;
namespace CoffeeShopTestDb.ViewModels.Business;
public class RefundPageViewModel
{
    public Payment Payment { get; set; } = null!;
    public List<Refund> Refunds { get; set; } = new();
    public List<InventoryTransaction> Consumption { get; set; } = new();
    public List<InventoryTransaction> Returns { get; set; } = new();
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public decimal Completed => Refunds.Where(r => r.Status == "Completed").Sum(r => r.Amount);
    public decimal Held => Refunds.Where(r => r.Status == "Pending" || r.Status == "Approved").Sum(r => r.Amount);
    public decimal Available => Math.Max(0, Payment.Amount - Completed - Held);
}
