using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models.Customer;
using CoffeeShopTestDb.ViewModels.Blog;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public class BlogController : Controller
    {
        private readonly CoffeeShopDbContext _context;

        private readonly ILogger<BlogController> _logger;

        public BlogController(
            CoffeeShopDbContext context,
            ILogger<BlogController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ==========================================
        // 1. GET PUBLISHED BLOG POSTS
        // ==========================================

        private IQueryable<BlogPost> PublishedPosts()
        {
            return _context.BlogPosts
                .AsNoTracking()
                .Where(x =>
                    x.IsPublished &&
                    x.PublishedAt != null);
        }

        // ==========================================
        // 2. CUSTOMER BLOG INDEX
        // ==========================================

        [HttpGet("/Blog")]
        [HttpGet("/Blog/Index")]
        public async Task<IActionResult> Index(
            string? search,
            string? category,
            int page = 1)
        {
            const int pageSize = 9;

            // Always initialize ViewModel

            var model = new PostList
            {
                Posts = new List<PostCard>(),
                CurrentPage = 1,
                TotalPages = 1,
                TotalPosts = 0,
                PublishedPosts = 0,
                DraftPosts = 0,
                Search = search?.Trim(),
                Category = category?.Trim()
            };

            // Get published articles

            var query = PublishedPosts();

            // =====================================
            // SEARCH
            // =====================================

            if (!string.IsNullOrWhiteSpace(model.Search))
            {
                string keyword = model.Search;

                query = query.Where(x =>
                    x.Title.Contains(keyword) ||
                    x.Summary.Contains(keyword) ||
                    x.Content.Contains(keyword) ||
                    x.Category.Contains(keyword));
            }

            // =====================================
            // CATEGORY FILTER
            // =====================================

            if (!string.IsNullOrWhiteSpace(model.Category))
            {
                string selectedCategory = model.Category;

                query = query.Where(x =>
                    x.Category == selectedCategory);
            }

            // =====================================
            // TOTAL POSTS
            // =====================================

            int totalPosts = await query.CountAsync();

            model.TotalPosts = totalPosts;

            model.PublishedPosts = totalPosts;

            // =====================================
            // PAGINATION
            // =====================================

            model.TotalPages = Math.Max(
                1,
                (int)Math.Ceiling(
                    totalPosts / (double)pageSize));

            model.CurrentPage = Math.Clamp(
                page,
                1,
                model.TotalPages);

            // =====================================
            // LOAD BLOG ARTICLES
            // =====================================

            model.Posts = await query
                .OrderByDescending(x => x.PublishedAt)
                .ThenByDescending(x => x.BlogPostId)

                .Skip(
                    (model.CurrentPage - 1) * pageSize)

                .Take(pageSize)

                .Select(x => new PostCard
                {
                    BlogPostId = x.BlogPostId,

                    Title = x.Title,

                    Slug = x.Slug,

                    Summary = x.Summary,

                    Category = x.Category,

                    AuthorName = x.Author.FullName,

                    HasImage = x.CoverImage != null,

                    IsPublished = x.IsPublished,

                    ViewCount = x.ViewCount,

                    CreatedAt = x.CreatedAt,

                    PublishedAt = x.PublishedAt
                })

                .ToListAsync();

            // =====================================
            // DEBUG INFORMATION
            // =====================================

            _logger.LogInformation(
                "Blog page loaded. Total posts: {Total}, Current page: {Page}",
                model.TotalPosts,
                model.CurrentPage);

            // =====================================
            // RETURN VIEW WITH MODEL
            // =====================================

            return View(
                "~/Views/Blog/Index.cshtml",
                model);
        }

        // ==========================================
        // 3. BLOG ARTICLE DETAILS
        // ==========================================

        [HttpGet("/Blog/Details")]
        public async Task<IActionResult> Details(
            string? slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return NotFound();
            }

            var article = await PublishedPosts()

                .Where(x => x.Slug == slug)

                .Select(x => new ArticlePage
                {
                    BlogPostId = x.BlogPostId,

                    Title = x.Title,

                    Summary = x.Summary,

                    Content = x.Content,

                    Category = x.Category,

                    AuthorName = x.Author.FullName,

                    HasImage = x.CoverImage != null,

                    ViewCount = x.ViewCount,

                    PublishedAt = x.PublishedAt

                })

                .FirstOrDefaultAsync();

            if (article == null)
            {
                return NotFound();
            }

            // =====================================
            // INCREASE VIEW COUNT
            // =====================================

            int updated = await _context.BlogPosts

                .Where(x =>
                    x.BlogPostId == article.BlogPostId &&
                    x.IsPublished &&
                    x.PublishedAt != null)

                .ExecuteUpdateAsync(setters => setters

                    .SetProperty(
                        x => x.ViewCount,
                        x => x.ViewCount + 1));

            if (updated == 0)
            {
                return NotFound();
            }

            article.ViewCount++;

            // =====================================
            // RELATED ARTICLES
            // =====================================

            article.RelatedPosts = await PublishedPosts()

                .Where(x =>
                    x.Category == article.Category &&
                    x.BlogPostId != article.BlogPostId)

                .OrderByDescending(x => x.PublishedAt)

                .Take(3)

                .Select(x => new PostCard
                {
                    BlogPostId = x.BlogPostId,

                    Title = x.Title,

                    Slug = x.Slug,

                    Summary = x.Summary,

                    Category = x.Category,

                    AuthorName = x.Author.FullName,

                    HasImage = x.CoverImage != null,

                    ViewCount = x.ViewCount,

                    IsPublished = x.IsPublished,

                    CreatedAt = x.CreatedAt,

                    PublishedAt = x.PublishedAt

                })

                .ToListAsync();

            return View(
                "~/Views/Blog/Details.cshtml",
                article);
        }

        // ==========================================
        // 4. CUSTOMER BLOG COVER IMAGE
        // ==========================================

        [HttpGet("/Blog/Cover/{id:int}")]
        public async Task<IActionResult> Cover(int id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            var image = await PublishedPosts()

                .Where(x => x.BlogPostId == id)

                .Select(x => x.CoverImage)

                .FirstOrDefaultAsync();

            if (image == null || image.Length == 0)
            {
                return NotFound();
            }

            return File(image, "image/jpeg");
        }
    }
}