using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoffeeShopTestDb.Models.Customer
{
    [Table("BlogPost")]
    public class BlogPost
    {
        [Key]
        public int BlogPostId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Slug { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Category { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Summary { get; set; }
            = string.Empty;

        [Required]
        public string Content { get; set; }
            = string.Empty;

        public byte[]? CoverImage { get; set; }

        public int AuthorUserId { get; set; }

        public bool IsPublished { get; set; } = false;

        public int ViewCount { get; set; } = 0;

        public DateTime CreatedAt { get; set; }
            = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? PublishedAt { get; set; }

        [ForeignKey(nameof(AuthorUserId))]
        public User Author { get; set; } = null!;
    }
}