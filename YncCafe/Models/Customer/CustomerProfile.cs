using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShopTestDb.Models.Customer
{
    [Table("CustomerProfile")]
    public class CustomerProfile
    {
        [Key]
        public int CustomerProfileId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [Range(1, 120)]
        public int Age { get; set; }

        [Required]
        [MaxLength(30)]
        public string Gender { get; set; } = string.Empty;

        public byte[]? ProfilePhoto { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;
    }
}