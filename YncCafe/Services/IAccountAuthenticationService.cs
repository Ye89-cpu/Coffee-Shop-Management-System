
using CoffeeShopTestDb.Models;

namespace CoffeeShopTestDb.Services
{
    public interface IAccountAuthenticationService
    {
        Task<User?> AuthenticateAsync(
            string email,
            string password
        );
    }
}
