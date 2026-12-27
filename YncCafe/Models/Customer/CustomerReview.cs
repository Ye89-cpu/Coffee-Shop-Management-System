using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShopTestDb.Models.Customer
{
    [Table("CustomerReview")]
    public class CustomerReview
    {
        [Key]
        public int ReviewId { get; set; }

        public int OrderId { get; set; }

        public int CustomerUserId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [Required]
        [MaxLength(2000)]
        public string ReviewText { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Status { get; set; }
            = "Pending";

        public bool ShowProfile { get; set; }

        [MaxLength(2000)]
        public string? AdminReply { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public int? ReviewedByUserId { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}