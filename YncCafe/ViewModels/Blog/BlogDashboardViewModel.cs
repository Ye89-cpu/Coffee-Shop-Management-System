namespace CoffeeShopTestDb.ViewModels.Blog
{
    public class BlogDashboardViewModel
    {
        public int TotalPosts { get; set; }

        public int PublishedPosts { get; set; }

        public int DraftPosts { get; set; }

        public int TotalCategories { get; set; }

        public string? Search { get; set; }

        public string? Category { get; set; }

        public string? Status { get; set; }

        public List<BlogCardViewModel> Posts
        { get; set; } = new();

        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; set; } = 1;
    }
}