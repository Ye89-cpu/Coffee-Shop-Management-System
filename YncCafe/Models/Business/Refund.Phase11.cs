using System.ComponentModel.DataAnnotations;
namespace CoffeeShopTestDb.Models.Business;

public partial class Refund
{
    public int? RequestedByUserId { get; set; }
    public int? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    [MaxLength(500)] public string? ReviewNote { get; set; }
    public int? PayoutStartedByUserId { get; set; }
    public DateTime? PayoutStartedAt { get; set; }
    [MaxLength(100)] public string? PayoutReference { get; set; }
    public Guid? ClientRequestId { get; set; }
}
