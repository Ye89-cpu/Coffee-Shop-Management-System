using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShopTestDb.Models.Customer
{
    [Table("CustomerFavourite")]
    public class CustomerFavourite
    {
        [Key]
        public int FavouriteId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int MenuId { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.Now;
    }
}