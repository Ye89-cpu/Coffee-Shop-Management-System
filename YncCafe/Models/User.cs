using System.ComponentModel.DataAnnotations;

namespace CoffeeShopTestDb.Models
{
    public class User
    {
        public int UserId { get; set; }

        [Required]
        [MaxLength(150)]
        public string FullName { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(256)]
        public string Email { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(500)]
        public string PasswordHash { get; set; }
            = string.Empty;

        public int RoleId { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public int CustomerSessionVersion { get; set; } = 0;

        public Role Role { get; set; } = null!;
    }
}