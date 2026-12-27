using CoffeeShopTestDb.Models.Customer;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Data.Business
{
    public partial class CoffeeShopBusinessDbContext
    {
        public DbSet<CustomerFavourite> CustomerFavourites
        {
            get;
            set;
        } = null!;
    }
}