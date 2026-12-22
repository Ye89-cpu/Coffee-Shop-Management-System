using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.Models
{
    public class PointTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CustomerId { get; set; } = string.Empty;

        public int Points { get; set; }

        public string Type { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;
    }
}