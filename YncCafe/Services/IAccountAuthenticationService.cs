
using CoffeeShopTestDb.Models;

namespace CoffeeShopTestDb.Services
{
    public interface IAccountAuthenticationService
    {
        Task<User?> AuthenticateAsync(
            string email,
            string password);

        Task<User> RegisterCustomerAsync(
            string fullName,
            string email,
            string password);
    }
}
