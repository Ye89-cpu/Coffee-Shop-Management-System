using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.Models
{
    public class CustomerLoyalty
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; } = string.Empty;

        public int TotalPoints { get; set; } = 0;

        public int LifetimePoints { get; set; } = 0;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        [Timestamp]
        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}