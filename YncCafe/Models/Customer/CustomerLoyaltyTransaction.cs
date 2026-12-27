using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShopTestDb.Models.Customer
{
    [Table("CustomerLoyaltyTransaction")]
    public class CustomerLoyaltyTransaction
    {
        [Key]
        public int LoyaltyTransactionId { get; set; }

        public int UserId { get; set; }

        public int? OrderId { get; set; }

        public int? PaymentId { get; set; }

        public int? RefundId { get; set; }

        [Required]
        [MaxLength(30)]
        public string TransactionType { get; set; }
            = string.Empty;

        public int CupChange { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.Now;
    }
}