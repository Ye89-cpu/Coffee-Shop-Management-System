using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.Models.Business;

public partial class Refund
{
    // Legacy rows are marked Legacy by the database migration.
    // New requests must be either a full-order refund or a whole order-line refund.
    [MaxLength(20)]
    public string RefundScope { get; set; } = "Legacy";

    public int? OrderItemId { get; set; }
}
