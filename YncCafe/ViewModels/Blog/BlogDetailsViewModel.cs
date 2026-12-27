namespace CoffeeShopTestDb.ViewModels.Blog
{
    public class BlogDetailsViewModel
    {
        public int BlogPostId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Summary { get; set; }
            = string.Empty;

        public string Content { get; set; }
            = string.Empty;

        public string Category { get; set; }
            = string.Empty;

        public string AuthorName { get; set; }
            = string.Empty;

        public bool HasImage { get; set; }

        public DateTime? PublishedAt { get; set; }

        public int ReadingMinutes { get; set; }

        public List<BlogCardViewModel> RelatedPosts
        { get; set; } = new();
    }
}