using CoffeeShopTestDb.Models.Customer;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Data.Business
{
    public partial class CoffeeShopBusinessDbContext
    {
        public DbSet<CustomerReview> CustomerReviews
        {
            get;
            set;
        } = null!;
    }
}