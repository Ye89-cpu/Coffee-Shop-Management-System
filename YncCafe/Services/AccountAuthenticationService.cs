
using CoffeeShopTestDb.Data;
using CoffeeShopTestDb.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoffeeShopTestDb.Services
{
    public class AccountAuthenticationService
        : IAccountAuthenticationService
    {
        private readonly CoffeeShopDbContext _context;

        private readonly IPasswordHasher<User> _passwordHasher;

        public AccountAuthenticationService(
            CoffeeShopDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<User?> AuthenticateAsync(
            string email,
            string password)
        {
            string normalizedEmail =
                email.Trim().ToLowerInvariant();

            // Find user and role
            var user = await _context.Users
                .Include(u => u.Role)
                .SingleOrDefaultAsync(u =>
                    u.Email.ToLower() == normalizedEmail
                );

            // Check user exists
            if (user == null)
            {
                return null;
            }

            // Check account status
            if (!user.IsActive)
            {
                return null;
            }

            // Check role status
            if (user.Role == null || !user.Role.IsActive ||
                user.Role.RoleName is not ("Admin" or "Cashier"))
            {
                return null;
            }

            // Verify password hash
            var result = LoginGuard.Verify(_passwordHasher, user, password);

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            // Upgrade password hash if required
            if (result ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(user, password);

                await _context.SaveChangesAsync();
            }

            return user;
        }
    }
}
