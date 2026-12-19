
using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.ViewModels.Business
{
    public class PaymentFormViewModel
    {
        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }

        public string TableNumber { get; set; }
            = string.Empty;

        public decimal TotalAmount { get; set; }

        [Required]
        public string Method { get; set; } = "Cash";

        public decimal? CashReceived { get; set; }

        [StringLength(50)]
        public string? BankingProvider { get; set; }

        [StringLength(100)]
        public string? TransactionReference { get; set; }

        public decimal? TransferredAmount { get; set; }

        public bool PaymentVerified { get; set; }
    }
}
